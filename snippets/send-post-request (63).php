<?php
$url = 'https://b2c.rs-cb.ru/v1/'.$url_path.'?api-version=1.0';
$ip = $_SERVER['REMOTE_ADDR'];

$options = array(
    'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".(isset($_SESSION['token']) ?$_SESSION['token']:'')."\r\n",
        'method'  => 'POST',
        'ignore_errors' => true,
        'content' => $body,
        ),
    'ssl'=>array(
        'verify_peer' => false,
        'verify_peer_name' => false,
    )

);

// Post-запрос на b2c
$context  = stream_context_create($options);
$response = file_get_contents($url, false, $context);

$_SESSION['header'] = substr($http_response_header[0], 9, 3);
$_SESSION['url'] = $url_path;

// Проверка статуса ответа
if ($_SESSION['header'] == '401') {
    $modx->log(MODX_LOG_LEVEL_ERROR, '|ip| '.$ip.' |url| '.$url.' |code| '.$_SESSION['header'].' |$response| '.$response.' |request| '.$body.' |url_from| '.$_SERVER['REQUEST_URI']);
    $modx->sendRedirect('/');
}

$result = (isset($json) && $json ? json_decode($response, true) : $response);

// Форма настроек сама показывает отказ, остальные операции возвращают к подтверждению.
if ($_SESSION['header'] == '403' && $url_path !== 'Manage') {
    $errorResponse = is_array($result) ? $result : json_decode($response, true);
    if (isset($errorResponse['error']['code']) && $errorResponse['error']['code'] === 'email-not-confirmed') {
        unset($_SESSION['manage']);
        $modx->sendRedirect('account/settings');
        return $result;
    }
}

// Запись в log-file
if ($_SESSION['header'] == '200' || $_SESSION['header'] == '202' || $_SESSION['header'] == '204')
    $modx->log(MODX_LOG_LEVEL_INFO, '|ip| '.$ip.' |url| '.$url.' |code| '.$_SESSION['header'].' |$response| '.$response.' |request| '.$body.' |url_from| '.$_SERVER['REQUEST_URI']);
else
    $modx->log(MODX_LOG_LEVEL_ERROR, '|ip| '.$ip.' |url| '.$url.' |code| '.$_SESSION['header'].' |$response| '.($_SESSION['header'] == '404' ? 'login failed' : $response).' |request| '.$body.' |url_from| '.$_SERVER['REQUEST_URI']);

return $result;
