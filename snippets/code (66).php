<?php
$url ='Account/Register('.$_SESSION['username'].')/Confirm('.$hook->getValue('code').')';

/*
$response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));
*/

$_SESSION['registration'] = 1;

$modx->sendRedirect($url);