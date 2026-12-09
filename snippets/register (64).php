<?php
//Регистрация пользователя
if ($hook->getValue('login') != '')
{

    $sname = $hook->getValue('sname');
    $name = $hook->getValue('fname');
    $login = $hook->getValue('login');
    $password = $hook->getValue('password');

    $url ='Account/Register';
    
    $body = ['username' => trim($login)];
    $body += ['password' => trim($password)];

    
    $response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => json_encode($body)
            ));
        
    switch ($_SESSION['header'])
    {
        case '400': $hook->addError('registration','Ошибка! Bad Request'); return false;
        case '409': $hook->addError('registration','Ошибка! Пользователь с таким email или номером телефона уже зарегистрирован. Пройдите процедуру восстановления пароля'); return false;
        case '204': $_SESSION['registration'] = 'code';    
                    $_SESSION['username'] = $login;
                    $_SESSION['password'] = $password;
                    $modx->sendRedirect("registration");
    }
    
    $hook->addError('registration','Ошибка! Bad Request'); return false;
}

//Обработка кода при регистрации
if ($hook->getValue('code') != '')
{
    $url ='Account/Register(\''.$_SESSION['username'].'\')/Confirm('.$hook->getValue('code').')';

    
    $response = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            ));
    
    switch ($_SESSION['header'])
    {
        case '400': $hook->addError('registration','Ошибка! Неверный ввод'); return false;
        case '404': $hook->addError('registration','Ошибка! Пользователь с указанным именем не найден'); return false;
        case '410': $hook->addError('registration','Ошибка! Неверный код, код устарел, неверный формат кода подтверждения'); return false;
    }
    
    
    if ($_SESSION['header'] == '204')
    {
        $username = $_SESSION['username'];
        $password = $_SESSION['password'];

        $url ='Account/Login';
        
        $body = ['username' => $username];
        $body += ['password' => $password];
        $body += ['UsingType' => 'pers-account'];
        $body += ['clientId' => 0];
        
        $response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'body' => json_encode($body),
            'json' => true,
            ));

        if ($_SESSION['header'] != '200' || empty($response['accessToken']))
        {
            // Регистрация завершилась, даже если API отклонил автоматический вход.
            if (!empty($response['error']['message'])) {
                $error = $response['error']['message'];
            } elseif ($_SESSION['header'] == '403') {
                $error = 'Вход запрещён. Аккаунт заблокирован.';
            } else {
                $error = 'Сервис входа не вернул корректный ответ. Попробуйте позже на странице входа.';
            }
            $hook->addError('registration', 'Регистрация подтверждена. '.$error);
            return false;
        }

        $_SESSION['token'] = $response['accessToken'];
        
        $modx->sendRedirect('services');
        return '';
    }
}

return '';