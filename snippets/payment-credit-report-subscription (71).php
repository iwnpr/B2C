<?php
if (!$_SESSION['services'][11]['available'])
  return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';

$html = '';

if ($paymentType!='')
{
    $url ='Service(21)/Pay';
    $redirectUrl = 'https://lk.rs-cb.ru/services';
    
    $body = ['payment' => (int)$paymentType];
    $body += ['redirectUrl' => $redirectUrl];

    $postRequest = $modx->runSnippet('send-post-request',array('url_path' => $url,'json' => true,'body' => json_encode($body),));
    
    switch ($_SESSION['header'])
    {
        case '424': $modx->sendRedirect('/acount/identification');return false;
        case '404': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400': $modx->sendRedirect('/services'); return false;
        case '401': $modx->sendRedirect('/');  return false;
    }
    
    $modx->sendRedirect($postRequest['paymentUri']); return '';
    return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Переадресация на другой ресурс</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
}

/* ИНФОРМАЦИЯ О ПОДПИСКАХ */
$response = $_SESSION['services'][11];

/* ФИО */
$url ='Manage/RequestNameData';
$responsePersonal = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
$_SESSION['personalData'] = $responsePersonal['value'];

/* ДОКУМЕНТЫ */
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
$html .=
'<section class="alerts-tabs">
    <div class="l-default"> 
    	<h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1>
    	<div class="alerts-tabs__tabs">
    		<div class="alerts-tabs__tabs-content">
    			<div class="alerts-tabs__tab active"><span>1</span> Ваши данные</div>
    			<div class="alerts-tabs__tab"><span>2</span> Доставка и&nbsp;период</div>
    			<div class="alerts-tabs__tab"><span>3</span> Оплата</div>
    		</div>			
        </div>
        <form id="payment" class="alerts-tabs__item-form form" method="post">
    		<div class="alerts-tabs__item active">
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
    
    			<div class="form__btns">
    				<a class="form__submit btn btn--green btn--next" href="">Далее</a>
    			</div>
    		</div> 
            
            <div class="alerts-tabs__item">
            	<div class="alerts-tabs__item-top">
            		<div class="alerts-tabs__item-title">Оформление</div>
            	</div>';
            
            $subscriptionArray = $response['subscriptions'];
            $arrayLength = count($response['subscriptions']);
            rsort($subscriptionArray);
            
            for($i = 0; $i < $arrayLength; $i++)
            {
                $html .= 
                '<div class="form__radios form__radios-prices">
        		    <div class="form__radio form__radio-prices active">
        			    <input type="radio" value="'.$i.'" name="tariff" required="" '. ($i == 0 ? 'checked' : '') .'>
        			    <div class="form__radio-btn"></div>
            			<label class="form__radio-label" for="tariff">'.$subscriptionArray[$i]['description'].'</label>
            			<label class="form__radio-label" for="tariff">'.$subscriptionArray[$i]['subscriptionCost'].'<span>&nbsp;₽</span></label>
        			</div>
    			</div>';
            }
            
    $html .=  '<div class="form__checkboxes">
                        <div class="form__checkboxes-items">
                            <div class="form__input form__checkbox">
                              <input type="checkbox" required="required" name="agreement">
                              <label class="form__checkbox-label" for="1">Я&nbsp;принимаю <a target="_blank" href="https://bki-ci.ru/templates/documents/offers/Oferta_Podpiska.pdf" style="color:#84b143; text-decoration: underline;">условия предоставления</a> услуги</label>
                        </div>
                    </div>
                </div>
                <div class="form__btns">
            		<a class="form__submit btn btn--prev" href="">Назад</a>
            		<a class="form__submit btn btn--green btn--next" id="SubmitButton" href="" disabled>Далее</a>
            	</div>
            </div>
            [[$paymentType]]
	   </form>
	</div>
</section>';


return $html;