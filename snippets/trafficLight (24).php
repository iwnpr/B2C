<?php
if (!isset($_SESSION['manage']))

{
    $url ='https://b2c.rs-cb.ru/v1/Manage?api-version=1.0';
    $options = array(
        'http' => array(
            'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
            'method'  => 'GET',
            'ignore_errors' => true
        ),
        'ssl' => array(
            'verify_peer' => false,
            'verify_peer_name' => false,
        )
    );
    
    $response = $modx->runSnippet('sendRequest',array(
        'url_path' => $url,
        'settings' => $options
        ));
        
    $_SESSION['manage'] = $response;
}

switch ($_SESSION['manage']['trafficLight'])
    {
        case 'R':
            $stringStatus = 'Плохая кредитная история';
            $pStatus = 'Плохая кредитная история. Вы имеете текущую задолженность и/или, возможно, имеете историческую задолженность сроком свыше 60 дней.';
            $statusClass = 'header-user-status__result_error';
            break;
        case 'Y':
            $stringStatus = 'Хорошая кредитная история';
            $pStatus = 'Хорошая кредитная история. У вас нет текущей задолженности, при этом вы имеете историческую задолженность сроком не более 60 дней.';
            $statusClass = 'header-user-status__result_warning';
            break;
        case 'G':
            $stringStatus = 'Отличная кредитная история';
            $pStatus = 'Отличная кредитная история. У вас нет текущей задолженности.';
            $statusClass = 'header-user-status__result_ok';
            break;
        case 'none':
            $stringStatus = 'Нет информации';
            $pStatus = 'В Бюро не найдена информация о вашем платёжном поведении, имеющихся кредитах и/или запросах из финансовых организаций. Это может означать, что у вас нет кредитов или при получении кредита информация в наше Бюро не передавалась.';
            $statusClass = 'header-user-status__result_empty';
            break;
        case 'request-only':
            $stringStatus = 'Нет кредитной истории в Бюро, но есть запросы по данному субъекту';
            $pStatus = 'В Бюро не найдена информация о вашем платёжном поведении и/или имеющихся кредитах. Это может означать, что у вас нет кредитов или при получении кредита информация в наше Бюро не передавалась. При этом в Бюро содержится информация о поступивших запросах в отношении вас от финансовых организаций.';
            $statusClass = 'header-user-status__result_empty';
    }

    if (!$_SESSION['manage']['identified'])
    {
        $stringStatus = 'Сервис недоступен';
        $pStatus = 'Сервис для неидентифицированного аккаунта недоступен.';
        $statusClass = 'header-user-status__result_empty';
    }
    
    return '<div data-v-e7511ce8 class="header-user-status__result '.$statusClass.'">'.$stringStatus.' </div>
	    	<div data-v-e7511ce8="" class="header-user-status__drop-down">
		    	<h4 data-v-e7511ce8="">Ваш статус </h4>
			   	<p data-v-e7511ce8="" id="pStatus" class="">'.$pStatus.'</p>
			</div>';