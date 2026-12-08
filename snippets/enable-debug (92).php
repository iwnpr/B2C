<?php
if (empty($_SESSION['token'])) {
    return 'Необходимо авторизоваться';
}

$_SESSION['debug-user'] = true;

//$html = '<pre>' . print_r($_SESSION, true) . '</pre>';
$html .= 'Режим отладки включён для пользователя';

return $html;