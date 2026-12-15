<?php
if(!isset($_SESSION['token']) || $_SESSION['token'] == '') {
    $modx->sendRedirect('/');
    return '';
}

// Сюда возвращаются после входа, регистрации и идентификации.
$previousStatus = isset($_SESSION['header']) ? $_SESSION['header'] : '';
$emailConfirmed = $modx->runSnippet('manage', array('item' => 'isEmailConfirmed'));
if ($_SESSION['header'] != '200') {
    return '';
}
if (!$emailConfirmed) {
    $modx->sendRedirect('account/settings');
    return '';
}

// Для подтверждённого профиля сохраняем прежний переход к личным данным.
switch ($previousStatus) {
    case '401':
        $modx->sendRedirect('/');
        return '';
    case '404':
        $modx->sendRedirect('personal');
        return '';
}

if(!isset($_SESSION['srvs']))
    $modx->runSnippet('SessionSrvSet');

$btnNA = 'Услуга недоступна';

/* 
    ЕСЛИ НЕ УКАЗАНЫ ПД И ФИО ПО УМОЛЧАНИЮ, УСТАНАВЛИВАЕМ 
*/
if($_SESSION['manage']['identified'] == 1 && $_SESSION['manage']['nameDataChosen'] == '' && $_SESSION['manage']['documentDataChosen'] == '') {
    /* 
        Список доступных для использования перс. данных (ФИО и ДР) для осуществления автоматических запросов. 
        Один из них должен быть установлен в качестве используемого по умолчанию (default) вызовом Choose. 
    */
    $url1 = 'Manage/RequestNameData';
    $response = $modx->runSnippet('send-request', array('url_path' => $url1, 'json' => true, 'method' => 'GET'));
    $_SESSION['personalData'] = $response['value'];
    
    /*
        Список документов доступных для осуществления автоматических запросов.
        Один должен быть установлен в качестве используемого по умолчанию (default) вызовом Choose.
    */
    $key = array_search(true, array_column($_SESSION['personalData'], 'default'));
    $url2 = 'Manage/RequestDocumentData';
    $response = $modx->runSnippet('send-request', array('url_path' => $url2, 'json' => true, 'method' => 'GET')); //4
    $_SESSION['documentData'] = $response['value'];
    
    /*
        Установить перс. данные для использования по умолчанию. Документы.
    */
    $keyDoc = array_search(true, array_column($_SESSION['documentData'], 'default'));
    $firstPersData = $_SESSION['personalData'][$key]['id'];
    $firstDocData = $_SESSION['documentData'][$keyDoc]['id'];
    $url3 = 'Manage/RequestNameData/Choose(' . $firstPersData . ')';
    $response = $modx->runSnippet('send-request', array('url_path' => $url3, 'json' => true, 'method' => 'PUT')); //5
    
    /*
        Установить перс. данные для использования по умолчанию. ФИО.
    */
    $url4 = 'Manage/RequestDocumentData/Choose(' . $firstDocData . ')';
    $response = $modx->runSnippet('send-request', array('url_path' => $url4, 'json' => true, 'method' => 'PUT')); //6
    $modx->sendRedirect('services');
}

/* 
    ЗАПРОС СПИСКА СЕРВИСОВ 
*/
$modx->runSnippet('UpdSessionSrv');
// if(!isset($_SESSION['services']))
//     $modx->runSnippet('UpdSessionSrv');

if($_SESSION['services'][16]['available']) {
    $url = 'Service(16)';
    $cost = $modx->runSnippet('send-request', array('url_path' => $url, 'json' => true, 'method' => 'GET')); //1
    if($_SESSION['header'] == '200') {
        $cost = $cost['subscriptionParam']['costOptions'];
        array_multisort(array_column($cost, 'cost'), SORT_ASC, $cost);
        $_SESSION['services'][16]['cost'] = $cost['0']['cost'];
    }
}

$html = '';

/* ФОРМИРОВАНИЕ БЛОКОВ С СЕРВИСАМИ */
foreach($_SESSION['srvs'] as $srv)
{
    $html.= '<div class="services__item">
                    <a class="services__item-question" href="">
                        <svg class="ico ico-mono-question"><use xlink:href="/templates/img/sprite-mono.svg#ico-mono-question"></use></svg><div class="message" data-id="0"><span>' . $srv['description'] . '</span></div>
                    </a>
                    <div class="services__item-top">
                        <div class="services__item-icon"><svg class="ico ico-mono-scoring"><use xlink:href="/templates/img/sprite-mono.svg#' . $srv['pageIcon'] . '"></use></svg></div>
                    	<div class="services__item-title">' . $srv['serviceName'] . '</div>
                    </div>';
    
    /* ФОРМИРОВАНИЕ ОПИСАНИЯ В ЗАВИСИМОСТИ ОТ ID СЕРВИСА */      
    switch($srv['id'])
    {
        //Подписка на кредитный отчет
        case 21:
            if(isset($_SESSION['services'][$srv['id']]['serviceSubscription']))
                $html.= '<div class="services__item-bottom"><strong>Оформлена подписка до ' . date("d.m.Y", strtotime($_SESSION['services'][$srv['id']]['serviceSubscription'])) . '</strong><a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">Услуга оплачена</a></div></div>';
                
            if(!isset($_SESSION['services'][$srv['id']]['serviceSubscription']) && isset($_SESSION['services'][$srv['id']]['paid'])) 
                $html.= '<div class="services__item-bottom">
                              <strong>' . ($srv['id'] == 21 && $_SESSION['services'][$srv['id']]['cost'] != 0 ? 'от ' : '') . ($_SESSION['services'][$srv['id']]['cost'] == 0 ? ($_SESSION['services'][$srv['id']]['available'] ? 'Бесплатно' : '') 
                              : 
                              $_SESSION['services'][$srv['id']]['cost'] . '&nbsp;₽') . '</strong>' . ($_SESSION['services'][$srv['id']]['available'] ? '<a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">' . $srv['btnText'] . '</a>' 
                              : 
                              '<a class="services__item-btn btn btn--grey" href="" disabled="disabled">' . $btnNA . '</a>') . '</div>
                            </div>';
            break;
        
        //Кредитный отчет
        case 1:
            if(!is_null($_SESSION['services'][$srv['id']]['paid']))
                $html.= '<div class="services__item-bottom"><strong>Услуга оплачена ' . date("d.m.Y", strtotime($_SESSION['services'][$srv['id']]['paid'])) . '</strong><a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">Услуга оплачена</a></div></div>';
        break;
        
        //Кредитный отчет
        case 11:
            if(!is_null($_SESSION['services'][$srv['id']]['paid']))
                $html.= '<div class="services__item-bottom"><strong>Услуга оплачена ' . date("d.m.Y", strtotime($_SESSION['services'][$srv['id']]['paid'])) . '</strong><a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">Услуга оплачена</a></div></div>';
        break;
        
        //Сервис оповещений
        case 16:
            if(!is_null($_SESSION['services'][$srv['id']]['paid']))
                $html.= '<div class="services__item-bottom"><strong>Услуга оплачена до ' . date("d.m.Y", strtotime($_SESSION['services'][$srv['id']]['paid'])) . '</strong><a class="services__item-btn btn btn--green" href="' . $srv['btnLink'] . '">Настроить</a></div></div>';
            break;
            
        //Кредитный скоринг
        case 47:
            if(!is_null($_SESSION['services'][$srv['id']]['paid']))
                $html.= '<div class="services__item-bottom"><strong>Бесплатно</strong> <a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">Заказать</a></div></div>';
            break;
    }
    
    if(isset($_SESSION['services'][$srv['id']]['serviceSubscription']) && $srv['id'] != 21)
    $html.= '<div class="services__item-bottom"><a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">Услуга оплачена</a></div></div>';
    
    if(!isset($_SESSION['services'][$srv['id']]['serviceSubscription']) && !isset($_SESSION['services'][$srv['id']]['paid'])) 
    {
        $html.= '<div class="services__item-bottom">
                   <strong>'.
                    ($srv['id'] == 21 && isset($_SESSION['services'][$srv['id']]['cost']) && $_SESSION['services'][$srv['id']]['cost'] != 0 ? 'от ' : '').
                    ($srv['id'] == 16 && $_SESSION['services'][$srv['id']]['cost'] != 0 ? 'от ' : '').
                    ($_SESSION['manage']['identified'] 
                    ?
                        ($_SESSION['services'][$srv['id']]['cost'] == 0 
                        ?   
                         ($_SESSION['services'][$srv['id']]['available'] 
                            ? 
                            'Бесплатно'
                            : 
                            'Доступны только ранее выданные отчеты')
                        : 
                        $_SESSION['services'][$srv['id']]['cost'] . '&nbsp;₽')
                    : '')
                        .'</strong>'. // Стоимость
                    (isset($_SESSION['services'][$srv['id']]['available']) && $_SESSION['services'][$srv['id']]['available'] // Кнопка
                        ? 
                        '<a class="services__item-btn btn btn--green" href="' . $srv['pageLink'] . '">' . $srv['btnText'] . '</a>' 
                        :
                        '<a class="services__item-btn btn btn--grey" href="" disabled="disabled">' . $btnNA . '</a>') . '</div>
                </div>';
    }
    
    
}

return $html;
