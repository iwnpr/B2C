<?php
$url ='Manage';
$response = $modx->runSnippet('send-request',array(
'url_path' => $url,
'json' => true,
'method' => 'GET',
));

$_SESSION['manage'] = $response;
return $_SESSION['manage'][$item];