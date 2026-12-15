<?php
$url = 'https://b2c.rs-cb.ru/v1/'.$url_path.'?api-version=1.0';
//$url = 'http://10.10.100.220:6444/v1/'.$url_path.'?api-version=1.0';
$ip = $_SERVER['REMOTE_ADDR'];

$options = array(
        'http' => array(
        'header'  => "Content-length: 0\r\n"."Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => $method,
        'content' => "",
        'ignore_errors' => true
        ),
    'ssl'=>array(
        'verify_peer' => false,
        'verify_peer_name' => false,
        )
    );


//get-запрос на b2c
$context  = stream_context_create($options);
$response = file_get_contents($url, false, $context);
if ($response === false) { }

//проверка статуса ответа
$_SESSION['header'] = substr($http_response_header[0], 9, 3);
$_SESSION['url'] = $url_path;

if ($_SESSION['header'] == '401') {
    $modx->log(MODX_LOG_LEVEL_ERROR, '|ip| '.$ip.' |url| '.$url.' |code| '.$_SESSION['header'].' |$response| '.$response.' |url_from| '.$_SERVER['REQUEST_URI']);
    $modx->sendRedirect('/');
}

$result = ($json?json_decode($response, true):$response);

// Прямые переходы к услугам возвращают на существующий шаг подтверждения.
if ($_SESSION['header'] == '403') {
    $errorResponse = $json ? $result : json_decode($response, true);
    if (isset($errorResponse['error']['code']) && $errorResponse['error']['code'] === 'email-not-confirmed') {
        unset($_SESSION['manage']);
        $modx->sendRedirect('account/settings');
        return $result;
    }
}

// При проверке почты не записываем в лог содержимое профиля.
$loggedResponse = $url_path === 'Manage' ? '[данные профиля скрыты]' : $response;
if ($_SESSION['header'] == '200' || $_SESSION['header'] == '202' || $_SESSION['header'] == '204')
    $modx->log(MODX_LOG_LEVEL_INFO, '|ip| '.$ip.' |url| '.$url.' |code| '.$_SESSION['header'].' |$response| '.$loggedResponse.' |url_from| '.$_SERVER['REQUEST_URI']);
else
    $modx->log(MODX_LOG_LEVEL_ERROR, '|ip| '.$ip.' |url| '.$url.' |code| '.$_SESSION['header'].' |$response| '.$loggedResponse.' |url_from| '.$_SERVER['REQUEST_URI']);

return $result;
