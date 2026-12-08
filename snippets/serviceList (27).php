<?php
if (!isset($_SESSION['token']))
    $modx->sendRedirect('#');

$services[0]['id'] = 47;
$services[0]['serviceName'] = 'Кредитный скоринг';
$services[0]['description'] = 'Кредитный скоринг позволяет оценить вашу кредитоспособность. На основании скоринга кредитные организации принимают решение об одобрении заявки на кредит. Кроме того, все чаще, скоринг применяется для проверки благонадежности соискателей при приеме на работу, продаже и сдаче недвижимости в аренду.';
$services[0]['pageIcon'] = '&#xe922;';
$services[0]['pageLink'] = '/services/credit-score';
$services[0]['btnText'] = 'Заказать';
$services[0]['btnLink'] = '/payment/credit-score'; 

$services[1]['id'] = 11;
$services[1]['serviceName'] = 'Кредитный отчет';
$services[1]['description'] = 'Кредитный отчет - это информация о вашей кредитной истории, оформленная в виде документа, разделы и содержание которого определены федеральным законом. В отчете содержатся сведения о принятых на себя обязательствах по договорам займа и кредитной дисциплине заемщика.';
$services[1]['pageIcon'] = '&#xe91d;';
$services[1]['pageLink'] = '/services/credit-report';
$services[1]['btnText'] = 'Получить';
$services[1]['btnLink'] = '/payment/credit-report';

$services[2]['id'] = 34;
$services[2]['serviceName'] = 'Сводный отчёт бюро';
$services[2]['description'] = 'Сводный кредитный отчет- это возможность получить информацию о своей кредитной истории из 2-х крупнейших БКИ в России в одном документе.';
$services[2]['pageIcon'] = '&#xe91f';
$services[2]['pageLink'] = '/services/credit-score';
$services[2]['btnText'] = 'Обновить данные';
$services[2]['btnLink'] = '/services/combined-report';

$services[3]['id'] = 1;
$services[3]['serviceName'] = 'Запрос в ЦККИ';
$services[3]['description'] = 'Получите список бюро кредитных историй, в которых хранится информация о Вашей кредитной истории. Также услуга позволяет изменить или аннулировать код субъекта кредитной истории.';
$services[3]['pageIcon'] = '&#xe921;';
$services[3]['pageLink'] = '/services/ccch-request';
$services[3]['btnText'] = 'Выполнить';
$services[3]['btnLink'] = '/payment/ccch-request';


$services[4]['id'] = 21;
$services[4]['serviceName'] = 'Подписка на кредитный отчет';
$services[4]['description'] = 'Сервис Бюро, который позволяет физическим лицам в течение года запрашивать неограниченное количество раз актуальную информацию о своей кредитной истории.';
$services[4]['pageIcon'] = '&#xe920;';
$services[4]['pageLink'] = '/payment/credit-report/subscription';
$services[4]['btnText'] = 'Подключить';
$services[4]['btnLink'] = '/payment/credit-report/subscription';


$services[5]['id'] = 16;
$services[5]['serviceName'] = 'Сервис оповещений';
$services[5]['description'] = 'Получайте уведомления об изменениях в Вашей кредитной истории. Услуга поможет защититься от кредитного мошенничества, уведомив об оформлении нового кредита.';
$services[5]['pageIcon'] = '&#xe922;';
$services[5]['pageLink'] = '/services/notifications';
$services[5]['btnText'] = 'Подключить';
$services[5]['btnLink'] = '/payment/notifications';


$btnNotAvalible = 'Услуга не активна';

$url ='https://b2c.rs-cb.ru/v1/Service?api-version=1.0';
$options = array(
        'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'ignore_errors' => true
        ),
    'ssl'=>array(
        'verify_peer' => false,
        'verify_peer_name' => false,
        )
    );

$responses = $modx->runSnippet('sendRequest',array(
        'url_path' => $url,
        'settings' => $options
        ));

$_SESSION['services'] = $responses['value'];

foreach ($responses['value'] as $response)
{
    $_SESSION['serviceList'][$response['id']] = [
        "name" => $response['name'],
        "cost" => $response['cost'],
        "oldCost" => $response['oldCost'],
        "costInfo" => $response['costInfo'],
        "subscriptions" => $response['subscriptions'],
        "description" => $response['description'],
        "paid" => $response['paid'],
        "available" => $response['available'],
        "isSubscription" => $response['isSubscription'],
        "orderRequired" => $response['orderRequired'],
        "refreshTime" => $response['refreshTime'],
        "serviceSubscription" => $response['serviceSubscription'],
        "freeReportRemainder" => $response['freeReportRemainder']
        ];
        
    
        
if ($response['subscriptions']!=[])
    $_SESSION['serviceList'][$response['subscriptions'][0]['payId']] = [
        "description" => $response['subscriptions'][0]['description'],
        "cost" => $response['subscriptions'][0]['subscriptionCost'],
        "available" => true,
        "subscriptionOldCost" => $response['subscriptions'][0]['subscriptionOldCost']
        ];
        
}

/*$_SESSION['serviceList'][16]['available'] = false;*/
/*$_SESSION['serviceList'][34]['available'] = false;*/

/*
$html = '<div data-v-e7511ce8="" class="services-list">';

foreach ($_SESSION['services'] as $service)
{
   $html = $html.'<div data-v-e7511ce8="" class="services-item">
                    <div data-v-e7511ce8="" data-mh="services" class="services-item__cont js-equal-height" style="height: 70px;">
                        <div data-v-e7511ce8="" class="services-item__info-ico"></div>  
                        <div data-v-e7511ce8="" class="services-item__info-drop">'.$services[$service['id']]['description'].'</div>
                        <a data-v-e7511ce8="" href="'.$services[$service['id']]['pageLink'].'" class="services-item__title">
                            <span data-v-e7511ce8="" class="services-item__ico">'.$services[$service['id']]['pageIcon'].'</span>'
                                .$services[$service['id']]['serviceName'].
                        '</a>
                        <div data-v-e7511ce8="" class="services-item-bottom-row">
    			            <div data-v-e7511ce8="" class="page-row page-row_no-wrap page-row_v-middle page-row_justify">
	    			            <div data-v-e7511ce8="" class="page-cell">
		    		                <div data-v-e7511ce8="" class="services-item__price">'
			    						.($service['cost']!=0?$service['cost'].'&nbsp;₽':'').                                                               
				    			    '</div>
					            </div>
			                    <div data-v-e7511ce8="" class="page-cell">
				                    <a data-v-e7511ce8="" href="'.($service['available']?$services[$service['id']]['btnLink'].'" class="btn-type1 btn-type1_mw2">':'" class="btn-type1 btn-type1_mw2 disabled">').//.$services[$service['id']]['btnLink'].'" class="btn-type1 btn-type1_mw2">
    				                    '<span data-v-e7511ce8="" class="btn-type1__text">'.($service['available']?$services[$service['id']]['btnText']:$btnNotAvalible).'</span>
	    			                </a>
	    			            </div>
		    		        </div>
			    	    </div>
				    </div>
			    </div>';
}

$html = $html.'</div>';

*/

$html = $html.'<div data-v-e7511ce8="" class="services-list">'; //var_dump($_SESSION['services'][1]['subscriptions'][0]['payId'])

foreach ($services as $service)
{
   $html = $html.
                '<div data-v-e7511ce8="" class="services-item">
                    <div data-v-e7511ce8="" data-mh="services" class="services-item__cont js-equal-height" style="height: 70px;">
                        <div data-v-e7511ce8="" class="services-item__info-ico">&#xe906;</div>  
                        <div data-v-e7511ce8="" class="services-item__info-drop">'.$service['description'].'</div>
                        <a data-v-e7511ce8="" href="'.$service['pageLink'].'" class="services-item__title">
                            <span data-v-e7511ce8="" class="services-item__ico">'.$service['pageIcon'].'</span>'
                                .$service['serviceName'].
                        '</a>
                        <div data-v-e7511ce8="" class="services-item-bottom-row">
    			            <div data-v-e7511ce8="" class="page-row page-row_no-wrap page-row_v-middle page-row_justify">
	    			            <div data-v-e7511ce8="" class="page-cell">
		    		                <div data-v-e7511ce8="" class="services-item__price">'
			    						.($_SESSION['serviceList'][$service['id']]['cost']==0?'Бесплатно':$_SESSION['serviceList'][$service['id']]['cost'].'&nbsp;₽').                                                               
				    			    '</div>
					            </div>
			                    <div data-v-e7511ce8="" class="page-cell">'
			                    .($_SESSION['serviceList'][$service['id']]['available']?
			                        '<a data-v-e7511ce8="" href="'.$service['btnLink'].'" class="btn-type1 btn-type1_mw2" class="btn-type1 btn-type1_mw2">'.
			                            '<span data-v-e7511ce8="" class="btn-type1__text">'.$service['btnText'].'</span>
			                        </a>'
			                        :'<div data-v-e7511ce8="" class="btn-type1 btn-type1_mw2 disabled">
			                            <span data-v-e7511ce8="" class="btn-type1__text">'.$btnNotAvalible.'</span>
			                          </div>').
	    			            '</div>
		    		        </div>
			    	    </div>
				    </div>
			    </div>';
}

$html = $html.'</div>';	

							

return $html;

//return $_SESSION['services']['value']['0']['id'];

//return var_dump($_SESSION['services']['0']);