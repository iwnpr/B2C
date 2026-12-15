<?php
$url ='Manage';
$response = $modx->runSnippet('send-request',array(
'url_path' => $url,
'json' => true,
'method' => 'GET',
));

$_SESSION['manage'] = $response;

// В настройках поясняем, почему остальные разделы пока недоступны.
if (isset($_SERVER['REQUEST_URI'])
    && trim(parse_url($_SERVER['REQUEST_URI'], PHP_URL_PATH), '/') === 'account/settings'
    && isset($response['isEmailConfirmed']) && !$response['isEmailConfirmed']
    && !$modx->getPlaceholder('fi.error.settings')) {
    $message = empty($response['email'])
        ? 'Укажите и подтвердите электронную почту, чтобы открыть доступ к личному кабинету.'
        : 'Подтвердите электронную почту, чтобы открыть доступ к личному кабинету.';
    $modx->setPlaceholder('fi.error.settings', $message);
}

return isset($response[$item]) ? $response[$item] : null;
