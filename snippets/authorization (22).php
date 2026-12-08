<?php
if(isset($_SESSION['token']))
    unset($_SESSION['token']);
    
if(isset($_SESSION['manage']))
    unset($_SESSION['manage']);

$username = urldecode($hook->getValue('username'));
$password = urldecode($hook->getValue('pass'));

$body = ['username' => $username];
$body += ['password' => $password];
$body += ['UsingType' => 'pers-account'];
$body += ['clientId' => 0];

$url = 'Account/Login';
$response = $modx->runSnippet('send-post-request',array(
        'url_path' => $url,
        'json' => true,
        'body' => json_encode($body),
        ));

switch ($_SESSION['header'])
{
    case '424': $error = $response['error']['message'];
    case '404': $error = $response['error']['message'];
    case '403': $error = 'Вход запрещен (Аккаунт заблокирован)';
    case '400': $error = 'Ошибка в имени пользователя или пароле';
}

if ((!isset($response['accessToken']) || $response['accessToken'] == '') || $_SESSION['header'] != '200') 
{
    $hook->addError('username','Ошибка! '.$error);
    return false;
}
    
$_SESSION['token'] = $response['accessToken'];

$modx->sendRedirect('services');
return true;