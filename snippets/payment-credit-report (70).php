<?php
if (is_null($_SESSION['manage']['identified'])||(!$_SESSION['manage']['identified']))
{
    $modx->sendRedirect('account/identification');
    return false;
}

$url ='Service(11)';
$responseService = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET',));
$html = '';

/* 3 ШАГ.
    Если стоимость равна 0 или сервис оплачен или подключена подписка на отчет, то закажем услугу
*/
if ($orderType != '' && ($responseService['cost'] == 0 || $responseService['serviceSubscription'] != '' || $responseService['paid'] != ''))
{
    if (!isset($_SESSION['credit_report']) || is_null($_SESSION['credit_report']) || (strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['credit_report'])) > 60)
    {
        $_SESSION['credit_report'] = date('d.m.Y H:i:s', time()); 
        
        //Закажем отчет    
        $url ='Service(11)/Order';
    
        $response = $modx->runSnippet('send-post-request',array(
                'url_path' => $url,
                'json' => true,
                'body' => "{}"
                ));
        
        switch ($_SESSION['header'])        
        {                                                                                                                                                                                                                                                                                           
            case '202': $modx->runSnippet('UpdSessionSrv'); return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Отчет успешно заказан</div></div><a class="btn btn--green" href="/credit-report">Перейти к списку отчетов</a></div></div></section>';
            case '401': $modx->sendRedirect('/');
            case '400': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Нет оплаты, ошибки во входных параметрах</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
            case '404': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Услуга с указанным ID недоступна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
            case '424': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Не выбраны ФИО и/или документ по умолчанию</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
            default: return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">'.var_dump($response).'</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
            break;
        }
    }
    else
    {
        return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Следующий отчет можно заказать через минуту после заказа предыдущего.</div></div><a class="btn btn--green" href="/credit-report">Назад</a></div></div></section>';
    }
}


/* 2 ШАГ.
    После отправки формы ниже - запрос редиректится на форму оплаты.
    Форма оплаты возвращает ссылку на которую редиректится ЛК.
    $pay - тип оплаты, получаем из формы.
*/
if ($paymentType != null)
{
    $url ='Service(11)/Pay';
    $body = [
        'payment' => (int)$paymentType,
        'redirectUrl' => 'https://lk.bki-ci.ru/credit-report'
    ];
    
    $postRequest = $modx->runSnippet('send-post-request',array(
        'url_path' => $url,
        'json' => true,
        'body' => json_encode($body),
        ));
    
    switch ($_SESSION['header'])
    {
        case '424': $modx->sendRedirect('/identification'); return '';
        case '404': '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400': $modx->sendRedirect('/services/'); return '';
        case '401': $modx->sendRedirect('/'); return '';
    }
    
    $modx->sendRedirect($postRequest['paymentUri']); return '';
    return '<section class="alerts-tabs">
                <div class="l-default"> 
                    <h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1> 
                    <div class="alerts-tabs__item active">
                	  <div class="alerts-tabs__item-top">
                		<div class="alerts-tabs__item-title">Переадресация на другой ресурс</div>
                	  </div>
                	  <a class="btn btn--green" href="/services/">На главную</a>
                    </div>
                 </div>
            </section>';
}

/*  1 ШАГ.
    Сначала строим форму в которой подтягиваются все данные.
    Доступны 3 шага:
        1) Выбор данных
        2) Выбор отчета
        3) выбор способа оплаты (опционально)
*/
if (!$responseService['available'])
  return 
   '<section class="alerts-tabs">
        <div class="l-default"> 
            <h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1> 
            <div class="alerts-tabs__item active">
        	  <div class="alerts-tabs__item-top">
        		<div class="alerts-tabs__item-title">Данная услуга не активна</div>
        	  </div>
        	  <a class="btn btn--green" href="/services">На главную</a>
            </div>
         </div>
    </section>';

//Перс данные ФИО
$url ='Manage/RequestNameData';
$responsePersonal = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
$_SESSION['personalData'] = $responsePersonal['value'];

//Перс данные документы
$key = array_search(true, array_column($_SESSION['personalData'], 'default'));
$url ='Manage/RequestDocumentData';
$responseDocument = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
$_SESSION['documentData'] = $responseDocument['value'];

if ($_SESSION['header'] == '401')
{
    $modx->sendRedirect('/');  
    return false;
}

/*Форма с данными*/
$keyDoc = array_search(true, array_column($_SESSION['documentData'], 'default'));  
$html .='<section class="alerts-tabs">
        	<div class="l-default"> 
        		<h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1>
        			<div class="alerts-tabs__tabs">
        				<div class="alerts-tabs__tabs-content">
        					<div class="alerts-tabs__tab active"><span>1</span> Ваши данные</div>
        					<div class="alerts-tabs__tab"><span>2</span> Оформление</div>';
					
	($responseService['cost'] == 0 || !is_null($responseService['serviceSubscription'])) ? '' : $html .= '<div class="alerts-tabs__tab"><span>3</span> Оплата</div>';
					
    $html .=  '</div>			
            </div>
            <form id="payment" class="alerts-tabs__item-form form" method="post">
    			<div class="alerts-tabs__item active">
    				<div class="alerts-tabs__item-top">
    					<div class="alerts-tabs__item-title">Выберите актуальные данные</div>
    				</div>
    				
    				<div class="form__inputs">
    					<div class="form__input" style="z-index:46">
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
    
    					<div class="form__input" style="z-index:45">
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
    
    				<div class="form__btns">
    					<a class="form__submit btn btn--green btn--next" href="">Далее</a>
    				</div>
    			</div> 
                
                <div class="alerts-tabs__item">
                	<div class="alerts-tabs__item-top">
                		<div class="alerts-tabs__item-title">Оформление</div>
                	</div>
                	<div class="form__radios form__radios-row">
                		<div class="form__radio form__radio-row  active" style="width:fit-content;">
                		  <input type="radio" name="orderType" value="0" checked>
                		  <div class="form__radio-btn"></div>
                		  <div>Единоразовый кредитный отчет ';
  
//Если стоимость КО 0 то отчет бесплатный и страницы с оплатой нет	  
if($responseService['cost'] == 0 || $responseService['serviceSubscription'] !='')
{
    $html .= $responseService['serviceSubscription'] !='' ? '- по подписке</div>' : '- бесплатно</div>';
    
            $html .= '</div>
                	</div>
                	<div class="alerts-tabs__item-top">
                        <div class="alerts-tabs__item-title"></div>
                    </div>
                	<div class="form__checkboxes">
                            <div class="form__checkboxes-items">
                                <div class="form__input form__checkbox">
                                  <input type="checkbox" required="required" name="agreement">
                                  <label class="form__checkbox-label" for="1">Я&nbsp;принимаю <a target="_blank" href="https://bki-ci.ru/templates/documents/offers/Credit_report.pdf" style="color:#84b143; text-decoration: underline;">условия предоставления</a> услуги</label>
                            </div>
                        </div>
                    </div>
                    <div class="form__btns">
                        <a class="form__submit btn btn--prev" href="">Назад</a>
                        <input type="submit" name="submit" value="Заказать" onclick="loading(this)" id="SubmitButton" class="btn btn--green" disabled>
                    </div>
                </div>
    	   </form>
    	</div>
    </section>';
}
else
{
      $html .='- '.$responseService['cost'] .'&nbsp;₽</div>
                		</div>
                	</div>
                	<div class="form__btns">
                		<a class="form__submit btn btn--prev" href="">Назад</a>
                		<a class="form__submit btn btn--green btn--next" onclick="loading(this)" href="">Далее</a>
                	</div>
                </div>
                [[$paymentType]]
        	   </form>
    	</div>
    </section>';
}

return $html;