<?php
$url ='https://b2c.rs-cb.ru/v1/Service(1)/Reports('.$guid.')/Format(0)/$value?api-version=1.0';

$options = array(
    'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'ignore_errors' => true
    ),
    "ssl" => array(
        "verify_peer" => false,
        "verify_peer_name" => false,
    )
);

try
{
    $context  = stream_context_create($options);
    $pdfString = file_get_contents($url, false, $context);
}
catch (Exception $error)
{
    //$response = $error['message'];
}

$file = 'templates/tmp/ckki-report.pdf';

file_put_contents($file, $pdfString);

if (file_exists($file))
        {
            header('Content-Description: File Transfer');
            header('Content-Type: application/octet-stream');
            header('Content-Disposition: attachment; filename='.basename($file));
            header('Content-Transfer-Encoding: binary');
            header('Expires: 0');
            header('Cache-Control: must-revalidate');
            header('Pragma: public');
            header('Content-Length: '.filesize($file));
            ob_clean();
            flush();
            readfile($file);
            unlink($file);
            exit;
        }

return $file;