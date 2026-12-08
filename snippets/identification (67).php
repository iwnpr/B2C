<?php
////TODO проверка header и сменить ссылку

$url ='Identification/Esia';

$esia = 'https://' . $_SERVER['HTTP_HOST'] . '/account/gos-identification-ok';
//$esia = 'http://'.$modx->getOption('site_url').'account/gos-identification-ok';
//$esia = !empty($_SERVER['HTTPS']) ? 'https' : 'http' . '://' . $_SERVER['HTTP_HOST'] . '/account/gos-identification-ok';

$response = $modx->runSnippet('send-post-request',array(
        'url_path' => $url,
        'json' => true,
        'body' => json_encode(['callBackUrl' => $esia ])
        ));


return $response['esiaRequestLink'];