<?php
if (is_null($_SESSION['manage']['identified'])||(!$_SESSION['manage']['identified']))
    $modx->sendRedirect('account/identification');

if (!$_SESSION['services'][16]['available'])
    return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';

$html = '';


/*
    Произошли изменения в персональных данных
        $alertHumanFio - ФИО
        $alertHumanDocument - Документ
    Оформление или погашение кредитов    
        $alertCntrOfor - Оформлен новый кредит
        $alertCntrClose - Погашен кредит
    
    Информирование о следующем платеже
        $alertCntrStm - Следующий платеж
    
    Кредитные карты
        $alertCntrLimit - Изменение кредитного лимита
        $alertCntrThresholdUtilAbsH - Утилизация кредитного лимита превысила пороговое значение
        $alertCntrThresholdUtilAbsL - Утилизация кредитного лимита ниже порогового значения
        
    Просроченная задолженность
        $alertCntrOverdueInc - Пропуск очередного платежа
        $alertCntrOverdueDec - Оплата ранее пропущенного платежа / платежей
    
    
    Запросы кредитной истории со стороны кредитных организаций
        $alertHumanRequest - Запрос кредитной истории
    
    Изменение кредитного рейтинга
        $alertHumanTrafficLightChange - Изменился кредитный рейтинг
        
    Выберите способ доставки оповещений
        $sms - SMS сообщения
        $mail - Оповещения на E-mail
    
    $agreement - Я принимаю условия предоставления услуги
*/
$_SESSION['alertHumanFio'] = $alertHumanFio == 'on' ? true : false;
$_SESSION['alertHumanDocument'] = $alertHumanDocument == 'on' ? true : false;
$_SESSION['alertCntrOfor'] = $alertCntrOfor == 'on' ? true : false;
$_SESSION['alertCntrClose'] = $alertCntrClose == 'on' ? true : false;
$_SESSION['alertCntrStm'] = $alertCntrStm == 'on' ? true : false;
$_SESSION['alertCntrLimit'] = $alertCntrLimit == 'on' ? true : false;
$_SESSION['alertCntrThresholdUtilAbsH'] = $alertCntrThresholdUtilAbsH == 'on' ? true : false;
$_SESSION['alertCntrThresholdUtilAbsL'] = $alertCntrThresholdUtilAbsL == 'on' ? true : false;
$_SESSION['humanTresholdUtilAbsH'] = $sliderInput1;
$_SESSION['humanTresholdUtilAbsL'] = $sliderInput2;
$_SESSION['alertCntrOverdueInc'] = $alertCntrOverdueInc == 'on' ? true : false;
$_SESSION['alertCntrOverdueDec'] = $alertCntrOverdueDec == 'on' ? true : false;
$_SESSION['alertHumanRequest'] = $alertHumanRequest == 'on' ? true : false;
$_SESSION['alertHumanTrafficLightChange'] = $alertHumanTrafficLightChange == 'on' ? true : false;

$url ='Service(16)';
$response = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
if ($_SESSION['header'] == '401') {
    $modx->sendRedirect('/');  
    return false;
}

/* ОПЛАТА */
if ($paymentType != '')
{
    $url ='Service(16)/Pay';
    $redirectUrl = 'https://lk.bki-ci.ru/notifications';

    $body = ['payment' => (int)$paymentType];
    $body += ['redirectUrl' => $redirectUrl];
    $body += ['subscriptionName' => $tariff];
    $body += ['alerts' => [
                        'alertHumanFio' => $_SESSION['alertHumanFio'],
                        'alertHumanDocument' => $_SESSION['alertHumanDocument'],
                        'alertCntrOfor' => $_SESSION['alertCntrOfor'],
                        'alertCntrClose' => $_SESSION['alertCntrClose'],
                        'alertCntrStm' => $_SESSION['alertCntrStm'],   
                        'alertCntrLimit' => $_SESSION['alertCntrLimit'],
                        'alertCntrThresholdUtilAbsH' => $_SESSION['alertCntrThresholdUtilAbsH'],
                        'alertCntrThresholdUtilAbsL' => $_SESSION['alertCntrThresholdUtilAbsL'],
                        'humanTresholdUtilAbsH' => $_SESSION['humanTresholdUtilAbsH'],
                        'humanTresholdUtilAbsL' => $_SESSION['humanTresholdUtilAbsL'],
                        'alertCntrOverdueInc' => $_SESSION['alertCntrOverdueInc'],
                        'alertCntrOverdueDec' => $_SESSION['alertCntrOverdueDec'],
                        'alertHumanRequest' => $_SESSION['alertHumanRequest'],
                        'alertHumanTrafficLightChange' => $_SESSION['alertHumanTrafficLightChange']
                    ]];
    
    $postRequest = $modx->runSnippet('send-post-request',array(
        'url_path' => $url,
        'json' => true,
        'body' => json_encode($body),
        ));
    
    switch ($_SESSION['header'])
    {
        case '424': $modx-> sendRedirect('acount/identification');return false;
        case '404': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400': $modx-> sendRedirect('notifications'); return false;
        case '401': $modx-> sendRedirect('/');  return false;
    }
    
    $modx->sendRedirect($postRequest['paymentUri']); return '';
    return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Переадресация на другой ресурс</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
}

/* ЗАКАЗ БЕСПЛАТНОЙ ПОДПИСКИ */
if ($tariff == 'subscription-type-0105')
{
    //Закажем услугу оповещения    
    $url ='Service(16)/Order';
    
    $body = ['orderMode' => 'extend-alert-subscription'];
    $body += ['SubscriptionName' => 'subscription-type-0105'];
    $body += ['NotificationMethods' => [
                    'Sms' => $sms == 'on' ? true : false, 
                    'Email' => $mail == 'on' ? true : false
                    ]];
    $body += ['alerts' => [
                    'alertHumanFio' => $alertHumanFio == 'on' ? true : false,
                    'alertHumanDocument' => $alertHumanDocument == 'on' ? true : false,
                    'alertCntrOfor' => $alertCntrOfor == 'on' ? true : false,
                    'alertCntrClose' => $alertCntrClose == 'on' ? true : false,
                    'alertCntrStm' => $alertCntrStm == 'on' ? true : false,   
                    'alertCntrLimit' => $alertCntrLimit == 'on' ? true : false,
                    'alertCntrThresholdUtilAbsH' => $alertCntrThresholdUtilAbsH == 'on' ? true : false,
                    'alertCntrThresholdUtilAbsL' => $alertCntrThresholdUtilAbsL == 'on' ? true : false,
                    'humanTresholdUtilAbsH' => $sliderInput1,
                    'humanTresholdUtilAbsL' => $sliderInput2,
                    'alertCntrOverdueInc' => $alertCntrOverdueInc == 'on' ? true : false,
                    'alertCntrOverdueDec' => $alertCntrOverdueDec == 'on' ? true : false,
                    'alertHumanRequest' => $alertHumanRequest == 'on' ? true : false,
                    'alertHumanTrafficLightChange' => $alertHumanTrafficLightChange == 'on' ? true : false
                ]];
    
    $response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => json_encode($body),
            ));

    switch ($_SESSION['header'])
    {
        case '202': $modx->runSnippet('UpdSessionSrv'); return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Услуга оповещений успешно подключена</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>'; return true;
        case '401': $modx->sendRedirect('/'); return false;
        case '424': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не доступна/div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Ошибка при получении услуги/div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
    }
    
    $modx -> sendRedirect ('/payment/notifications');
}

/* НАСТРОЙКА ОПОВЕЩЕНИЙ */
if ($response['paid'] != null && $tariff == 'settings')
{
    $body = ['orderMode' => 'change-alert-channels'];
    $body += ['NotificationMethods' => [
                    'Sms' => $sms == 'on' ? true : false, 
                    'Email' => $mail == 'on' ? true : false
                    ]];

    //Настроим услугу оповещения    
    $url ='Service(16)/Order';
    $response = $modx->runSnippet('send-post-request',array('url_path' => $url,'json' => true,'body' => json_encode($body),));
    
    switch ($_SESSION['header'])
    {
        //case '202': $modx->sendRedirect('/notifications'); return true;
        case '401': $modx->sendRedirect('/'); return false;
        case '424': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не доступна/div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Ошибка при получении услуги/div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
    }

    $body = ['orderMode' => 'change-alert-set'];
    $body += ['alerts' => [
                    'alertHumanFio' => $alertHumanFio == 'on' ? true : false,
                    'alertHumanDocument' => $alertHumanDocument == 'on' ? true : false,
                    'alertCntrOfor' => $alertCntrOfor == 'on' ? true : false,
                    'alertCntrClose' => $alertCntrClose == 'on' ? true : false,
                    'alertCntrStm' => $alertCntrStm == 'on' ? true : false,   
                    'alertCntrLimit' => $alertCntrLimit == 'on' ? true : false,
                    'alertCntrThresholdUtilAbsH' => $alertCntrThresholdUtilAbsH == 'on' ? true : false,
                    'humanTresholdUtilAbsH' => $sliderInput1,
                    'alertCntrThresholdUtilAbsL' => $alertCntrThresholdUtilAbsL == 'on' ? true : false,
                    'humanTresholdUtilAbsL' => $sliderInput2,
                    'alertCntrOverdueInc' => $alertCntrOverdueInc == 'on' ? true : false,
                    'alertCntrOverdueDec' => $alertCntrOverdueDec == 'on' ? true : false,
                    'alertHumanRequest' => $alertHumanRequest == 'on' ? true : false,
                    'alertHumanTrafficLightChange' => $alertHumanTrafficLightChange == 'on' ? true : false
    ]];
    
    $response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => json_encode($body),
            ));

    switch ($_SESSION['header'])
    {
        case '202': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Услуга оповещений успешно настроена</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>'; return true;
        case '401': $modx-> sendRedirect('/'); return false;
        case '424': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не доступна/div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Ошибка при получении услуги/div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';  
    }
    
    $modx -> sendRedirect ('/payment/notifications');
}

/* Форма для заказа оповещений */
//Перс данные ФИО
$url ='Manage/RequestNameData';
$responsePersonal = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
$_SESSION['personalData'] = $responsePersonal['value'];
$key = array_search(true, array_column($_SESSION['personalData'], 'default'));

//Перс данные документы
$url ='Manage/RequestDocumentData';
$responseDocument = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
$_SESSION['documentData'] = $responseDocument['value'];
$keyDoc = array_search(true, array_column($_SESSION['documentData'], 'default'));

if ($_SESSION['header'] == '401')
{
    $modx->sendRedirect('/');  
    return false;
}

/* ПРОВЕРКА НАЛИЧИЯ БЕСПЛАТНОЙ ПОДПИСКИ */
$arrLength = count($response['subscriptionParam']['costOptions']);
$noFree = true;
for ($i = 0; $i < $arrLength; $i++) {
    if($response['subscriptionParam']['costOptions'][$i]['cost'] == 0)
    {
        $noFree = false;
        break;
    }
}


$html .= 
'<section class="alerts-tabs">
    <div class="l-default"> 
        <h1 class="alerts-tabs__title title title--h1">'.($response['paid'] == null ? 'Подключение оповещения':'Настройка оповещений').'</h1>
        <div class="alerts-tabs__tabs">
            <div class="alerts-tabs__tabs-content">
            	<div class="alerts-tabs__tab active"><span>1</span> Ваши данные</div>
            	<div class="alerts-tabs__tab"><span>2</span> Настройка событий</div>
            	<div class="alerts-tabs__tab"><span>3</span>'.($response['paid'] == null ? 'Доставка и период':'Доставка').'</div>'.
            	
               ($noFree && $response['paid'] == null ? '<div class="alerts-tabs__tab" id="paymentTabs_tab"><span>4</span> Оплата</div>' : '')
               
            .'</div>
        </div>
        <form class="alerts-tabs__item-form form" method="post" id="paymentAlerts">';
        	
/* ФИО + ПАСПОРТА 1 ВКЛАДКА */	
$html .=	
        '<div class="alerts-tabs__item active">
            <div class="alerts-tabs__item-top">
                <div class="alerts-tabs__item-title">Выберите актуальные данные</div>
            </div>
            <div class="form__inputs">
				<div class="form__input">
					<label for="name">Фамилия Имя Отчество</label>
					<div class="select">
						<select class="select select-hidden" name="fio">';

						$index = 0;
						foreach($_SESSION['personalData'] as $person)
						{
							$html .= '<option '.($index == $key? ' selected ': '').' value="'.$person['id'].'">'.$person['lastName'].' '.$person['firstName'].' '.$person['middleName'].'</option>';
							$index += 1;
						}

						$html .='</select>
					</div>
				</div>

				<div class="form__input">
					<label  for="document">Документ</label>
					<div class="select">
						<select class="select select-hidden" name="document">';

						$index = 0;
						foreach($_SESSION['documentData'] as $document)
						{
							$html .= '<option '.($index == $keyDoc? ' selected ': '').' value="'.$document['id'].'">'.$document['seria'].' '.$document['number'].', выдан '.date("d.m.Y", strtotime($document['date'])).'</option>';
							$index += 1;
						}

						$html .= '</select>
					</div>
				</div>
				<p style="padding:15px">Переданные в Бюро источниками сведения могут содержать неточности или ошибки.<br>Из предложенного списка следует выбрать актуальные персональные данные в целях исключения ошибки при формировании запроса.</p>
			</div>
			<div class="form__btns"><a class="form__submit btn btn--green btn--next" href="">Далее</a></div>
		</div>';
    			
/* ТРИГГЕРЫ ДЛЯ ОПОВЕЩЕНИЙ 2 ВКЛАДКА */	
if($response['paid'] != null)
{
    $html .= '<div class="alerts-tabs__item">
                <div class="alerts-tabs__item-top">
                    <div class="alerts-tabs__item-title">Отметьте данные об изменениях</div>
                </div>
                <div class="alerts-tabs__item-subtitle">Отметьте те данные об изменениях в которых Вы хотели бы получать оповещения. Данный параметр можно настроить в любой момент при подключении услуги. </div>
                <div class="form__checkboxes">
                  <div class="form__checkboxes-number">1</div>
                  <div class="form__checkboxes-items">
                	<div class="form__checkboxes-title">Произошли изменения в персональных данных</div>
                	
                	<div class="form__input form__checkbox">
                	  <input type="checkbox" id="1" name="alertHumanFio" '.($response['subscriptionParam']['alerts']['alertHumanFio'] ? 'checked':'').'>
                	  <label class="form__checkbox-label" for="1">Ф.И.О. </label>
                	</div>
                	
                	<div class="form__input form__checkbox">
                	  <input type="checkbox" id="2" name="alertHumanDocument" '.($response['subscriptionParam']['alerts']['alertHumanDocument'] ? 'checked':'').'>
                	  <label class="form__checkbox-label" for="2">Паспортные данные</label>
                	</div>
                	
                  </div>
                </div>
                
        		<div class="form__checkboxes">
        		  <div class="form__checkboxes-number">2</div>
        		  <div class="form__checkboxes-items">
        		  
        			<div class="form__checkboxes-title">Оформление или погашение кредитов</div>
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="3" name="alertCntrOfor" '.($response['subscriptionParam']['alerts']['alertCntrOfor'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="3">Оформлен новый кредит</label>
        			</div>
        			
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="4" name="alertCntrClose" '.($response['subscriptionParam']['alerts']['alertCntrClose'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="4">Погашен кредит</label>
        			</div>
        		  
        		  </div>
        		</div>
        		
        		<div class="form__checkboxes">
        		  <div class="form__checkboxes-number">3</div>
        		  <div class="form__checkboxes-items">
        		  
        			<div class="form__checkboxes-title">Информирование о следующем платеже</div>
        			
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="5" name="alertCntrStm" '.($response['subscriptionParam']['alerts']['alertCntrStm'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="5">Следующий платеж</label>
        			</div>
        		  
        		  </div>
        		</div>
        		
        		<div class="form__checkboxes">
        		  <div class="form__checkboxes-number">4</div>
        		  <div class="form__checkboxes-items">
        		  
        			<div class="form__checkboxes-title">Кредитные карты</div>
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="6" name="alertCntrLimit" '.($response['subscriptionParam']['alerts']['alertCntrLimit'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="6">Изменение кредитного лимита</label>
        		    </div>
        			
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="7" name="alertCntrThresholdUtilAbsH" '.($response['subscriptionParam']['alerts']['alertCntrThresholdUtilAbsH'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="7">Утилизация кредитного лимита превысила пороговое значение</label>
        			</div>
        			
        			<div class="form__input form__range" id="slider-1" '.($response['subscriptionParam']['alerts']['alertCntrThresholdUtilAbsH'] ? '' : 'style="display: none;').'>
        			    <input type="text" id="slider1value" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] : '5').'" style="border-radius:0">
                        <input type="range" min="5" max="100" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] : '5').'" name="sliderInput1" id="slider1">
                        <div class="range-caption">
                            <span>5</span> 
                            <span>100</span>
                        </div>
                    </div>
                    
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="8" name="alertCntrThresholdUtilAbsL" '.($response['subscriptionParam']['alerts']['alertCntrThresholdUtilAbsL'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="8">Утилизация кредитного лимита ниже порогового значения</label>
        			</div>
        			
        			<div class="form__input form__range" id="slider-2" '.($response['subscriptionParam']['alerts']['alertCntrThresholdUtilAbsL'] ? '' : 'style="display: none;').'">
        			    <input type="text" id="slider2value" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] : '5').'" style="border-radius:0">
                        <input type="range" min="5" max="100" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] : '5').'" name="sliderInput2" id="slider2">
                        <div class="range-caption">
                            <span>5</span> 
                            <span>100</span>
                        </div>
                    </div>
                    
        		  </div>
        		</div>
        		
        		<div class="form__checkboxes">
        		  <div class="form__checkboxes-number">5</div>
        		  <div class="form__checkboxes-items">
        		  
        			<div class="form__checkboxes-title">Просроченная задолженность</div>
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="9" name="alertCntrOverdueInc" '.($response['subscriptionParam']['alerts']['alertCntrOverdueInc'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="9">Пропуск очередного платежа</label>
        			</div>
        			
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="10" name="alertCntrOverdueDec" '.($response['subscriptionParam']['alerts']['alertCntrOverdueDec'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="10">Оплата ранее пропущенного платежа / платежей</label>
        			</div>
        			
        		  </div>
        		</div>
        		
        		<div class="form__checkboxes">
        		  <div class="form__checkboxes-number">6</div>
        		  <div class="form__checkboxes-items">
        		  
        			<div class="form__checkboxes-title">Запросы кредитной истории со стороны кредитных организаций</div>
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="11" name="alertHumanRequest" '.($response['subscriptionParam']['alerts']['alertHumanRequest'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="11">Запрос кредитной истории</label>
        			</div>
        			
        		  </div>
        		</div>
        		
        		<div class="form__checkboxes">
        		  <div class="form__checkboxes-number">7</div>
        		  <div class="form__checkboxes-items">
        		  
        			<div class="form__checkboxes-title">Изменение кредитного рейтинга</div>
        			<div class="form__input form__checkbox">
        			  <input type="checkbox" id="12" name="alertHumanTrafficLightChange" '.($response['subscriptionParam']['alerts']['alertHumanTrafficLightChange'] ? 'checked':'').'>
        			  <label class="form__checkbox-label" for="12">Изменился кредитный рейтинг</label>
        			</div>
        			
        		  </div>
        		</div>
        		
        		<div class="form__btns">
        			<a class="form__submit btn btn--prev" href="">Назад</a>
        			<a class="form__submit btn btn--green btn--next" href="" id="NextButtonTwo">Далее</a>
        		</div>
        	</div>
        	
        	<div class="alerts-tabs__item">
                <div class="alerts-tabs__item-top">
                    <div class="alerts-tabs__item-title">Выберите способ отправки оповещений</div>
                </div>	
                        
                <div class="form__checkboxes form__checkboxes-top">
                
                  <div class="form__input form__checkbox">
                	<input type="checkbox" id="6" name="sms" '.($response['subscriptionParam']['notificationMethods']['sms'] ? 'checked':'').'>
                	<label class="form__checkbox-label" for="6">Оповещения по SMS</label>
                  </div>
                  
                  <div class="form__input form__checkbox">
                	<input type="checkbox" id="7" name="mail" '.($response['subscriptionParam']['notificationMethods']['email'] ? 'checked':'').'>
                	<label class="form__checkbox-label" for="7">Оповещения по E-mail</label>
                  </div>
                  
                </div>
                        
                <div class="form__inputs form__inputs-top">
                
        			<div class="form__input">
        				<label>Ваш номер телефона:</label>
        				<label class="info-icon [[!manage:is=`1`:then=`info-icon_ok`:else=`info-icon_error`?&item=`isPhoneNumberConfirmed`]]" style="pointer-events: none;" for="tel">[[!manage:is=`1`:then=`&#xe913;`:else=`&#xe914;`?&item=`isPhoneNumberConfirmed`]]</label>
        				<input type="tel" id="tel" name="tel" value="[[!manage?&item=`phoneNumber`]]" required style="background:#e2e2e2" disabled>
        			</div>
        			
        			<div class="form__input">
        				<label>Ваш E-mail:</label>
        				<label class="info-icon [[!manage:is=`1`:then=`info-icon_ok`:else=`info-icon_error`? &item=`isEmailConfirmed`]]" style="pointer-events: none;" for="email">[[!manage:is=`1`:then=`&#xe913;`:else=`&#xe914;`?&item=`isEmailConfirmed`]]</label>
        				<input type="email" id="email" name="email" value="[[!manage? &item=`email`]]" required style="background:#e2e2e2" disabled>
        			</div>
        			
        		</div>
        	
            	<div class="alerts-tabs__item-top">
            	  <div class="alerts-tabs__item-title">Укажите период действия подписки</div>
            	</div>
            	
                <div class="form__radios form__radios-prices">
                    <div class="form__radio form__radio-prices active">
                        <input type="radio" value="settings" name="tariff" required checked>
                        <div class="form__radio-btn"></div>
                        <label class="form__radio-label" for="tariff">Настройка параметров</label>
                        <label class="form__radio-label" for="tariff"></label>
                    </div>
                </div>
                
                <div class="form__checkboxes">
                    <div class="form__checkboxes-items">
                    
                        <div class="form__input form__checkbox">
                            <input type="checkbox" required="required" name="agreement">
                            <label class="form__checkbox-label" for="1">Я&nbsp;принимаю <a target="_blank" href="https://bki-ci.ru/templates/documents/Notifications.pdf" style="color:#84b143; text-decoration: underline;">условия предоставления</a> услуги</label>
                        </div>
                        
                    </div>
                </div>
            
                <div class="form__btns" id="lastBtns">
                    <a class="form__submit btn btn--prev" href="">Назад</a>
                    <input type="submit" id="NextButtonThree" class="form__submit btn btn--green" onclick="loading(this)" value="Подтвердить" disabled>
                </div>
            </div>
        </form>
    </div>
</section>';
}
else
{
    $html .=  	
            '<div class="alerts-tabs__item">
    		  <div class="alerts-tabs__item-top">
    			<div class="alerts-tabs__item-title">Отметьте данные об изменениях</div>
    		  </div>
    		  <div class="alerts-tabs__item-subtitle">Отметьте те данные об изменениях в которых Вы хотели бы получать оповещения. Данный параметр можно настроить в любой момент при подключении услуги. </div>
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">1</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Произошли изменения в персональных данных</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="1" name="alertHumanFio" checked>
    				  <label class="form__checkbox-label" for="1">Ф.И.О. </label>
    				</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="2" name="alertHumanDocument" checked>
    				  <label class="form__checkbox-label" for="2">Паспортные данные</label>
    				</div>
    			  </div>
    			</div>
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">2</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Оформление или погашение кредитов</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="3" name="alertCntrOfor" checked>
    				  <label class="form__checkbox-label" for="3">Оформлен новый кредит</label>
    				</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="4" name="alertCntrClose" checked>
    				  <label class="form__checkbox-label" for="4">Погашен кредит</label>
    				</div>
    			  </div>
    			</div>
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">3</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Информирование о следующем платеже</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="5" name="alertCntrStm">
    				  <label class="form__checkbox-label" for="5">Следующий платеж</label>
    				</div>
    			  </div>
    			</div>
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">4</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Кредитные карты</div>
    				
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="6" name="alertCntrLimit">
    				  <label class="form__checkbox-label" for="6">Изменение кредитного лимита</label>
    				</div>
    				
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="7" name="alertCntrThresholdUtilAbsH">
    				  <label class="form__checkbox-label" for="7">Утилизация кредитного лимита превысила пороговое значение</label>
    				</div>
    				
    				<div class="form__input form__range" id="slider-1" style="display: none;">
    				    <input type="text" id="slider1value" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] : '5').'" style="border-radius:0">
                        <input type="range" min="5" max="100" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsH'] : '5').'" name="sliderInput1" id="slider1">
                        <div class="range-caption">
                            <span>5</span> 
                            <span>100</span>
                        </div>
                    </div>
    				
    				
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="8" name="alertCntrThresholdUtilAbsL">
    				  <label class="form__checkbox-label" for="8">Утилизация кредитного лимита ниже порогового значения</label>
    				</div>
    				
    				<div class="form__input form__range" id="slider-2" style="display: none;">
    				    <input type="text" id="slider2value" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] : '5').'" style="border-radius:0">
                        <input type="range" min="5" max="100" value="'.($response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] != '' ? $response['subscriptionParam']['alerts']['humanTresholdUtilAbsL'] : '5').'" name="sliderInput2" id="slider2">
                        <div class="range-caption">
                            <span>5</span> 
                            <span>100</span>
                        </div>
                    </div>
    				
    			  </div>
    			</div>
    			
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">5</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Просроченная задолженность</div>
    				
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="9" name="alertCntrOverdueInc">
    				  <label class="form__checkbox-label" for="9">Пропуск очередного платежа</label>
    				</div>
    				
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="10"name="alertCntrOverdueDec">
    				  <label class="form__checkbox-label" for="10">Оплата ранее пропущенного платежа / платежей</label>
    				</div>
    				
    			  </div>
    			</div>
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">6</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Запросы кредитной истории со стороны кредитных организаций</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="11" name="alertHumanRequest">
    				  <label class="form__checkbox-label" for="11">Запрос кредитной истории</label>
    				</div>
    			  </div>
    			</div>
    			
    			<div class="form__checkboxes">
    			  <div class="form__checkboxes-number">7</div>
    			  <div class="form__checkboxes-items">
    				<div class="form__checkboxes-title">Изменение кредитного рейтинга</div>
    				<div class="form__input form__checkbox">
    				  <input type="checkbox" id="12" name="alertHumanTrafficLightChange">
    				  <label class="form__checkbox-label" for="12">Изменился кредитный рейтинг</label>
    				</div>
    			  </div>
    			</div>
    			
    			<div class="form__btns">
        			<a class="form__submit btn btn--prev" href="">Назад</a>
        			<a class="form__submit btn btn--green btn--next" href="" id="NextButtonTwo">Далее</a>
    			</div>
    		</div>';
            			
    /*Способы доставки оповещений 3 вкладка*/			
    $html .=    
            '<div class="alerts-tabs__item">
                <div class="alerts-tabs__item-top">
                    <div class="alerts-tabs__item-title">Выберите способ отправки оповещений</div>
                </div>	
                
                <div class="form__checkboxes form__checkboxes-top">
                  <div class="form__input form__checkbox">
                	<input type="checkbox" id="6" name="sms">
                	<label class="form__checkbox-label" for="6">Оповещения по SMS</label>
                  </div>
                  <div class="form__input form__checkbox">
                	<input type="checkbox" id="7" name="mail">
                	<label class="form__checkbox-label" for="7">Оповещения по E-mail</label>
                  </div>
                </div>
                
                <div class="form__inputs form__inputs-top">
                  <div class="form__input">
                	<label>Ваш номер телефона:</label>
                	<label class="info-icon [[!manage:is=`1`:then=`info-icon_ok`:else=`info-icon_error`?&item=`isPhoneNumberConfirmed`]]" style="pointer-events: none;" for="tel">[[!manage:is=`1`:then=`&#xe913;`:else=`&#xe914;`?&item=`isPhoneNumberConfirmed`]]</label>
                	<input type="tel" id="tel" name="tel" value="[[!manage?&item=`phoneNumber`]]" required style="background:#e2e2e2" disabled>
                  </div>
                <div class="form__input">
                	<label>Ваш E-mail:</label>
                	<label class="info-icon [[!manage:is=`1`:then=`info-icon_ok`:else=`info-icon_error`? &item=`isEmailConfirmed`]]" style="pointer-events: none;" for="email">[[!manage:is=`1`:then=`&#xe913;`:else=`&#xe914;`?&item=`isEmailConfirmed`]]</label>
                	<input type="email" id="email" name="email" value="[[!manage? &item=`email`]]" required style="background:#e2e2e2" disabled>
                </div>
    		</div>
    			
    		<div class="alerts-tabs__item-top">
    		  <div class="alerts-tabs__item-title">Укажите период действия подписки</div>
    		</div>';

    /* СТОИМОСТЬ СЕРВИСА И СРОКИ ПОДПИСКИ */
    rsort($response['subscriptionParam']['costOptions']);
    
    for ($i = 0; $i < $arrLength; $i++) {
        $html .= '<div class="form__radios form__radios-prices">
        		  <div class="form__radio form__radio-prices active">
        			<input type="radio" value="'.$response['subscriptionParam']['costOptions'][$i]['name'].'" name="tariff" '.($response['paid']==''?'required':'').' '.($i == 0 ? 'checked':'').'>
        			<div class="form__radio-btn"></div>
        			<label class="form__radio-label" for="tariff">'.$response['subscriptionParam']['costOptions'][$i]['description'].'</label>'.
        			
        		    ($response['subscriptionParam']['costOptions'][$i]['cost'] == 0 ? '<label class="form__radio-label" for="tariff">Бесплатно</label>' : '<label class="form__radio-label" for="parameters-1">'.$response['subscriptionParam']['costOptions'][$i]['cost'].'<span>&nbsp;₽</span></label>')
        		  
        		  .'</div></div>';
    }

    $html .= '<div class="form__checkboxes">
                        <div class="form__checkboxes-items">
                            <div class="form__input form__checkbox">
                              <input type="checkbox" required="required" name="agreement">
                              <label class="form__checkbox-label" for="1">Я&nbsp;принимаю <a target="_blank" href="https://bki-ci.ru/templates/documents/offers/Notifications.pdf" style="color:#84b143; text-decoration: underline;">условия предоставления</a> услуги</label>
                        </div>
                    </div>
                </div>
            <div class="form__btns" id="lastBtns">
    		    <a class="form__submit btn btn--prev" href="">Назад</a>'.
    		    
    		  ($noFree ? '<a class="form__submit btn btn--green btn--next" id="NextButtonThree" href="" disabled>Далее</a>' : '<input type="submit" id="NextButtonThree" class="form__submit btn btn--green" value="Заказать" disabled>')
    	    
    	    .'</div>
    	    </div>'.
    	    
    	     ($noFree ? '[[$paymentType]]' : '')
    	     
    	    .'</form>
    	  </div>
    </section>';
}

return $html;