<?php
$email = $hook->getValue('set-email');
$phone = $hook->getValue('set-phone');
$password = $hook->getValue('first-password');
$password_confirmation = $hook->getValue('second-password');

$body = [];
if ($email != '' && (!isset($_SESSION['manage']['email']) || $email != $_SESSION['manage']['email'])) $body+= ['email' => $email];
if ($phone != '' && (!isset($_SESSION['manage']['phoneNumber']) || $phone != $_SESSION['manage']['phoneNumber'])) $body+= ['phone' => $phone];
if ($body != []) {
    $url = 'Manage';
    $response = $modx->runSnippet('send-post-request', array('url_path' => $url, 'json' => true, 'body' => json_encode($body)));
    switch ($_SESSION['header']) {
        case '200':
            // После смены адреса прежнее подтверждение больше не действует.
            $_SESSION['manage'] = $response;
            $message = !empty($response['isEmailConfirmed'])
                ? 'Данные успешно сохранены'
                : 'Адрес сохранён. Подтвердите электронную почту кодом из письма.';
            $hook->addError('settings', $message);
            return false; //$modx->sendRedirect('account/settings');
            
        case '401':
            $modx->sendRedirect('/');
            return '';
        case '400':
            $hook->addError('settings', 'Ошибка ! Телефон или e-mail не соответствуют формату.');
            return false;
        case '403':
            // Ошибка относится к текущей форме, поэтому оставляем пользователя в настройках.
            if (!empty($response['error']['message'])) {
                $hook->addError('settings', $response['error']['message']);
            }
            return false;
        case '409':
            $hook->addError('settings', 'Ошибка ! Телефон или e-mail прнадлежит другому пользователю.');
            return false;
    }
}
if ($password != '') {
    if ($password == $password_confirmation) {
        $url = 'Manage/SetPassword';
        $response = $modx->runSnippet('send-post-request', array('url_path' => $url, 'json' => true, 'body' => json_encode(['newPassword' => $password])));
        switch ($_SESSION['header']) {
            case '204':
                $hook->addError('settings', 'Данные успешно сохранены');
                return false;
            case '401':
                $modx->sendRedirect('/');
            case '400':
                $hook->addError('settings', 'Ошибка!');
                return false;
        }
    } else {
        $hook->addError('settings', 'Ошибка! Пароли не совпадают!');
        return false;
    }
}
return true;
