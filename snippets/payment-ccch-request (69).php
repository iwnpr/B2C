<?php
if (!$_SESSION['services'][1]['available']) return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';

/*
    $paymentType - Тип оплаты (Карта, Робокасса и т.д.)
    $requestType - Тип заказа в ЦККИ (Список БКИ, аннулирование кода и т.д.)
*/

$html ='';

/*
    ШАГ 2.
    РЕДИРЕКТ НА ФОРМУ ОПЛАТЫ
*/
if ($agreement != '' && $paymentType != '')
{
    if($requestType != '')
        switch ($requestType)
        {
            case 0:
                $_SESSION['ccch'] = 'InquiryBKI'; //Получить список БКИ, в которых хранится кредитная история
                break;
            case 1:
                $_SESSION['ccch'] = 'AnnulCode'; //Аннулировать код субъекта кредитной истории
                break;
            case 2:
                $_SESSION['ccch'] = 'ChangeCode'; //Сформировать или изменить код субъекта кредитной истории
                $_SESSION['ccchCode'] = $ccchCode;
                break;
            case 3:
                $_SESSION['ccch'] = 'ProvisionalCode'; //Сформировать дополнительный код субъекта кредитной истории
                $_SESSION['ccchCode'] = $ccchCode;
                break;
        }
    
    $url = 'Service(1)/Pay';
    $redirectUrl = 'https://lk.bki-ci.ru/ccch-request';

    $_SESSION['ccch-agreement'] = $agreement;
    $_SESSION['ccch-paymentType'] = $paymentType;

    $postRequest = $modx->runSnippet('send-post-request', array(
        'url_path' => $url,
        'json' => true,
        'body' => json_encode(['payment' => (int)$paymentType, 'redirectUrl' => $redirectUrl], JSON_UNESCAPED_SLASHES)
    ));
    
    switch ($_SESSION['header'])
    {
        case '424':
            $modx->sendRedirect('/acount/identification');
            return '';
        case '404':
            return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
        case '400':
            $modx->sendRedirect('/ccch-request');
            return '';
        case '401':
            $modx->sendRedirect('/');
            return '';
    }

    $modx->sendRedirect($postRequest['paymentUri']);
    return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Переадресация на другой ресурс</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';
}

if ($requestType != '')
{
    switch ($requestType)
    {
        case 0:
            $_SESSION['ccch'] = 'InquiryBKI'; //Получить список БКИ, в которых хранится кредитная история
            break;
        case 1:
            $_SESSION['ccch'] = 'AnnulCode'; //Аннулировать код субъекта кредитной истории
            break;
        case 2:
            $_SESSION['ccch'] = 'ChangeCode'; //Сформировать или изменить код субъекта кредитной истории
            $_SESSION['ccchCode'] = $ccchCode;
            break;
        case 3:
            $_SESSION['ccch'] = 'ProvisionalCode'; //Сформировать дополнительный код субъекта кредитной истории
            $_SESSION['ccchCode'] = $ccchCode;
            break;
    }

    //Обновим персональные данные
    $url = 'Manage/RequestNameData/Choose(' . $name . ')';
    $response = $modx->runSnippet('send-request', array('url_path' => $url,'json' => true,'method' => 'PUT'));

    $url = 'Manage/RequestDocumentData/Choose(' . $document . ')';
    $response = $modx->runSnippet('send-request', array('url_path' => $url,'json' => true,'method' => 'PUT'));

    $url = 'Service(1)';
    $service = $modx->runSnippet('send-request', array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
    ));

    //Проверим code ответа
    if ($_SESSION['header'] == '401')
    {
        $modx->sendRedirect('/');
        return false;
    }

    if ($service['orderRequired'])
    {
        if ($_SESSION['ccch-request'] == '' || ((strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['ccch-request'])) > 60))
        {
            $_SESSION['ccch-request'] = date('d.m.Y H:i:s', time());
            $url = 'Service(1)/Order';
            $_SESSION['ccchCode'] != '' ? $body = ['requestType' => $_SESSION['ccch'], 'code' => $_SESSION['ccchCode']] : $body = ['requestType' => $_SESSION['ccch']];
            
            
            $response = $modx->runSnippet('send-post-request', array(
                'url_path' => $url,
                'json' => true,
                'body' => json_encode($body) ,
            ));

            switch ($_SESSION['header'])
            {
                case '202':
                    $_SESSION['ccchCode'] = '';
                    $_SESSION['ccch'] = '';
                    $modx->sendRedirect('/ccch-request');
                case '401':
                    $modx->sendRedirect('/');
            }

            $_SESSION['ccchCode'] = '';
            $_SESSION['ccch'] = '';
            $modx->sendRedirect('/services');
        }
    }

    return $html;
}

$url = 'Service(1)';

    $service = $modx->runSnippet('send-request', array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
    ));

/*
    ШАГ 3.
    ЗАКАЗ ОТЧЕТА ЦККИ
*/
if (isset($pay))
{
    //Проверим code ответа
    if ($_SESSION['header'] == '401')
    {
        $modx->sendRedirect('/');
        return false;
    }

    if ($service['orderRequired'])
    {
        if ($_SESSION['ccch-request'] == '' || ((strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['ccch-request'])) > 60))
        {
            $_SESSION['ccch-request'] = date('d.m.Y H:i:s', time());
            $url = 'Service(1)/Order';

            $_SESSION['ccchCode'] != ''
            ? 
                $body = ['requestType' => $_SESSION['ccch'], 'code' => $_SESSION['ccchCode']] 
            : 
                $body = ['requestType' => $_SESSION['ccch']];

            $response = $modx->runSnippet('send-post-request', array(
                'url_path' => $url,
                'json' => true,
                'body' => json_encode($body) ,
            ));

            switch ($_SESSION['header'])
            {
                case '202':
                    $modx->runSnippet('UpdSessionSrv');
                    $modx->sendRedirect('/ccch-request');
                case '401':
                    $modx->sendRedirect('/');
            }

            if (isset($_SESSION['ccchCode'])) unset($_SESSION['ccchCode']);

            if (isset($_SESSION['ccch'])) unset($_SESSION['ccch']);

            $modx->sendRedirect('/services');
        }
    }

    return $html;
}

/*
    ШАГ 1.
    Начальная форма со всеми данными для ЦККИ
*/

// ЗАПРОС ФИО
$url = 'Manage/RequestNameData';
$response = $modx->runSnippet('send-request', array(
    'url_path' => $url,
    'json' => true,
    'method' => 'GET'
));
if ($_SESSION['header'] == '401')
{
    $modx->sendRedirect('/');
    return false;
}

// ЗАПРОС ДОКУМЕНТОВ
$_SESSION['personalData'] = $response['value'];
$key = array_search(true, array_column($_SESSION['personalData'], 'default'));
$url = 'Manage/RequestDocumentData';
$response = $modx->runSnippet('send-request', array(
    'url_path' => $url,
    'json' => true,
    'method' => 'GET'
));
if ($_SESSION['header'] == '401')
{
    $modx->sendRedirect('/');
    return '';
}

$_SESSION['documentData'] = $response['value'];
$keyDoc = array_search(true, array_column($_SESSION['documentData'], 'default'));

$html .= '<section class="alerts-tabs">
    	<div class="l-default"> 
    		<h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1>
    			<div class="alerts-tabs__tabs">
    				<div class="alerts-tabs__tabs-content">
    					<div class="alerts-tabs__tab active"><span>1</span> Ваши данные</div>'.
    				 ($requestType == '' && $service['orderRequired'] ? '' : '<div class="alerts-tabs__tab"><span>2</span> Оплата</div>')
					.'</div>			
                </div>
                <form id="payment" class="alerts-tabs__item-form form" method="post">
    			<div class="alerts-tabs__item active">
    				<div class="alerts-tabs__item-top">
    					<div class="alerts-tabs__item-title">Выберите вид выполняемого запроса</div>
    				</div>
    				
                	<div class="form__radios form__radios-prices">
                       <div class="form__radio form__radio-prices active">
                          <input type="radio" name="requestType" value="0" checked>
                          <div class="form__radio-btn"></div>
                          <label class="form__radio-label" for="requestType">Получить список БКИ в которых хранится кредитная история</label>
                          <label class="form__radio-label" for="requestType">' . $_SESSION['services'][1]['cost'] . '<span>&nbsp;₽</span></label>
                       </div>
                       <div class="form__radio form__radio-prices">
                          <input type="radio" name="requestType" value="1">
                          <div class="form__radio-btn"></div>
                          <label class="form__radio-label" for="requestType">Аннулировать код субъекта кредитной истории</label>
                          <label class="form__radio-label" for="requestType">' . $_SESSION['services'][1]['cost'] . '<span>&nbsp;₽</span></label>
                       </div>
                       <div class="form__radio form__radio-prices">
                          <input type="radio" name="requestType" value="2">
                          <div class="form__radio-btn"></div>
                          <label class="form__radio-label" for="requestType">Сформировать или изменить код субъекта кредитной истории</label>
                          <label class="form__radio-label" for="requestType">' . $_SESSION['services'][1]['cost'] . '<span>&nbsp;₽</span></label>
                       </div>
                       <div class="form__radio form__radio-prices">
                          <input type="radio" name="requestType" value="3">
                          <div class="form__radio-btn"></div>
                          <label class="form__radio-label" for="requestType">Сформировать дополнительный код субъекта кредитной истории</label>
                          <label class="form__radio-label" for="requestType">' . $_SESSION['services'][1]['cost'] . '<span>&nbsp;₽</span></label>
                       </div>
                    </div>
                    
                    <div class="form__inputs form__inputs-top" id="ccchCode" style="display:none">
                      <div class="form__input">
                        <label>Введите новый код субъекта:</label>
                        <input type="text" name="ccchCode" placeholder="Новый код субъекта" style="min-width: 100%;">
                        <span class="main-form__input-helper-ico"></span>
                        <div class="main-form__input-helper-drop-down-ccch">
                            Минимальная длина кода субъекта кредитной истории – не должна быть менее четырех знаков, максимальная – не должна быть более пятнадцати знаков. Код должен состоять из букв алфавита русского языка и цифр либо из букв латинского алфавита и цифр.
                        </div>
                      </div>
                    </div>
        				
    				<div class="alerts-tabs__item-top">
    					<div class="alerts-tabs__item-title">Проверьте правильность данных для запроса</div>
    				</div>
				    <div class="form__inputs">
    					<div class="form__input">
    					    <label  for="fio">Выберите ФИО</label>
    						<div class="select">
    							<select class="select select-hidden" name="fio">';

                    $index = 0;
                    foreach ($_SESSION['personalData'] as $person)
                    {
                        $html .= '<option ' . ($index == $key ? ' selected ' : '') . ' value="' . $person['id'] . '">' . $person['lastName'] . ' ' . $person['firstName'] . ' ' . $person['middleName'] . '</option>';
                        $index += 1;
                    }
                    
                    $html .= '</select>
    						</div>
    					</div>
    
    					<div class="form__input">
    						<label  for="document">Выберите документ</label>
    						<div class="select">
    							<select class="select select-hidden" name="document">';
                    
                    $index = 0;
                    foreach ($_SESSION['documentData'] as $document)
                    {
                        $html .= '<option ' . ($index == $keyDoc ? ' selected ' : '') . ' value="' . $document['id'] . '">' . $document['seria'] . ' ' . $document['number'] . ', выдан ' . date("d.m.Y", strtotime($document['date'])) . '</option>';
                        $index += 1;
                    }
                    
                    $html .= '</select>
    						</div>
    					</div>
					<p style="padding:15px">Переданные в Бюро источниками сведения могут содержать неточности или ошибки.<br>Из предложенного списка следует выбрать актуальные персональные данные в целях исключения ошибки при формировании запроса.</p>
			    </div>
			    <div class="form__checkboxes">
                        <div class="form__checkboxes-items">
                            <div class="form__input form__checkbox">
                              <input type="checkbox" required="required" name="agreement">
                              <label class="form__checkbox-label" for="1">Я&nbsp;принимаю <a target="_blank" href="https://bki-ci.ru/templates/documents/offers/CKKI.pdf" style="color:#84b143; text-decoration: underline;">условия предоставления</a> услуги</label>
                        </div>
                    </div>
                </div>'.
                ($requestType == '' && $service['orderRequired'] 
                ? 
                    '<div class="form__btns">
                        <input type="submit" class="form__submit btn btn--green" value="Получить">
                     </div>' 
                    : 
                    '<div class="form__btns">
                        <a class="form__submit btn btn--prev" href="">Назад</a>
                        <a id="SubmitButton" class="form__submit btn btn--green btn--next" onclick="loading(this)" href="" disabled>Далее</a>
                    </div>')
			    .'
		    </div>'.
		  ($requestType == '' && $service['orderRequired'] ? '' : '[[$paymentType]]')
	    .'</form>
    </div>
</section>';
return $html;