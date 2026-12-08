<?php
if ($_SESSION['manage']['phoneNumber'] == '' || $_SESSION['manage']['isPhoneNumberConfirmed'])
    $modx->sendRedirect('account/settings');

$url ='Manage/VerificationSms';

$response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => "{}"
            ));

switch ($_SESSION['header'])
    {
        case '401': $modx->sendRedirect('/');
        case '404': $modx->sendRedirect('account/settings');  
        case '410': $modx->sendRedirect('account/settings'); 
    }

return '';