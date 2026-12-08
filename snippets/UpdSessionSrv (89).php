<?php
/* 
    ЗАПРОС СПИСКА СЕРВИСОВ 
*/
$url = 'Service';
$responses = $modx->runSnippet('send-request', array('url_path' => $url, 'json' => true, 'method' => 'GET')); //1
$_SESSION['services'] = $responses['value'];

/* ЗАПИСЬ ОТВЕТА ПО СЕРВИСАМ В СЕССИЮ */
foreach($responses['value'] as $service)
{
    $_SESSION['services'][$service['id']] = [
        'name' => $service['name'], 
        'cost' => $service['cost'], 
        'oldCost' => $service['oldCost'], 
        'costInfo' => $service['costInfo'], 
        'subscriptions' => $service['subscriptions'], 
        'description' => $service['description'], 
        'paid' => $service['paid'], 
        'available' => $service['available'], 
        'isSubscription' => $service['isSubscription'], 
        'orderRequired' => $service['orderRequired'], 
        'refreshTime' => $service['refreshTime'], 
        'serviceSubscription' => $service['serviceSubscription'], 
        'freeReportRemainder' => $service['freeReportRemainder']
    ];
    
    if($service['subscriptions'] != []) {
        $_SESSION['services'][$service['subscriptions'][0]['payId']] = 
        [
            'description' => $service['subscriptions'][0]['description'], 
            'cost' => $service['subscriptions'][0]['subscriptionCost'], 
            'available' => $service['available'], 
            'subscriptionOldCost' => $service['subscriptions'][0]['subscriptionOldCost'], 
            'serviceSubscription' =>$service['serviceSubscription'], 
            'paid' => $service['paid']
        ];
    }
}

$_SESSION['services'][34]['available'] = false;
$_SESSION['services'][16]['available'] = false;