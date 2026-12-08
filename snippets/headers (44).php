<?php
return 'qwerty';

$url ='https://b2c.rs-cb.ru/v1/Manage/TrafficLight?api-version=1.0';

$options = array(
    'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'ignore_errors' => true
    ),
    "ssl" => array(
        "verify_peer" => false,
        "verify_peer_name" => false,
    )
);

try
{
    
    $context  = stream_context_create($options);
    $xmlString = file_get_contents($url, false, $context);
    return substr($http_response_header[0], 9, 3);
}
catch (Exception $error)
{
    //$response = $error['message'];
    return 'error!!!';
}