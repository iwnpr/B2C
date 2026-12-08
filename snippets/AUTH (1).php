<?php
$username=$hook->getValue('email');
    $password=$hook->getValue('password');
        
    $urls ='https://b2c.rs-cb.ru/v1/Account/Login?api-version=1.0';
    $optionss = array(
    'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n",
        'method'  => 'POST',
        'ignore_errors' => true,
        'content' => json_encode(['username' => $username, 'password' => $password, 'clientId'=> 0])
        )
    );
$context = stream_context_create($optionss);
$result = file_get_contents($urls, false, $context);

$modx->log(MODX_LOG_LEVEL_ERROR, '$result '.$result );

$res=json_decode($result);

$_SESSION[$res->accessToken];
$_SESSION['accessToken'] = $res->accessToken;
$modx->log(MODX_LOG_LEVEL_ERROR, $_SESSION['accessToken']);

$_SESSION[$res->token];
$_SESSION['token'] = $res->token;
$modx->log(MODX_LOG_LEVEL_ERROR, $_SESSION['token']);

$hook->addError('login',$result.'     '.$res);

return false;