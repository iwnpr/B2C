<?php
$code = $hook->getValue('emailCode');

$url ='Manage/VerificationEmail/Confirm('.$code.')';

$response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));
        
switch ($_SESSION['header'])
{
    case '400': $error = 'Введен неверный код'; $hook->addError('code','Ошибка! '.$error); return false;
    case '401': $modx->sendRedirect('/');
    case '404': $error = 'Код подтверждения недействителен';  $hook->addError('code','Ошибка! '.$error); return false;
    case '204': unset($_SESSION['manage']); $modx->sendRedirect('account/settings');
}