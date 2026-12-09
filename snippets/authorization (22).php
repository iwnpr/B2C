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

if ($_SESSION['header'] != '200' || empty($response['accessToken']))
{
    // Сообщение от API объясняет, в том числе, отказ из-за неподтверждённой почты.
    if (!empty($response['error']['message'])) {
        $error = $response['error']['message'];
    } elseif ($_SESSION['header'] == '403') {
        $error = 'Вход запрещён. Аккаунт заблокирован.';
    } elseif ($_SESSION['header'] == '400') {
        $error = 'Ошибка в имени пользователя или пароле.';
    } else {
        $error = 'Сервис входа не вернул корректный ответ. Попробуйте позже.';
    }

    $hook->addError('username','Ошибка! '.$error);
    return false;
}
    
$_SESSION['token'] = $response['accessToken'];

$modx->sendRedirect('services');
return true;