<?php
if (empty($guid)||empty($service)) $modx->sendRedirect('#');


$url ='Service('.$service.')/Reports('.$guid.')/Format(0)/$value';

if ($service==555)
    $url ='AgentsReport('.$guid.')/Types(0)/$value';

$options = array(
        'http' => array(
        'header'  => "Content-length: 0\r\n"."Content-type: application/pdf\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'content' => "",
        'ignore_errors' => true
        ),
    'ssl'=>array(
        'verify_peer' => false,
        'verify_peer_name' => false,
        )
    );

$url = 'https://b2c.rs-cb.ru/v1/'.$url.'?api-version=1.0';

//get-запрос на b2c
$context  = stream_context_create($options);
$pdfString = file_get_contents($url, false, $context);

$_SESSION['header'] = substr($http_response_header[0], 9, 3);

// Прямая ссылка на файл ведёт к подтверждению, если доступ к отчёту закрыт.
if ($_SESSION['header'] == '403') {
    $errorResponse = json_decode($pdfString, true);
    if (isset($errorResponse['error']['code']) && $errorResponse['error']['code'] === 'email-not-confirmed') {
        $modx->sendRedirect('account/settings');
        return '';
    }
}

switch ($_SESSION['header'])
    {
        case '400': return 'Запрашиваемый отчет не существует'; 
        case '401': $modx->sendRedirect('/'); return '';
        case '404': return 'Услуга с указанным ID недоступна'; break;
    }


if (empty($pdfString)) return '';

if ($_SESSION['header'] == '200')
{

    switch ($service)
    {
        case 1: 
            $file = 'templates/tmp/ccch-request-report.pdf';
            break;
        case 11:
            $file = 'templates/tmp/credit-report.pdf';
            break;
        case 34:
            $file = 'templates/tmp/combined_report.pdf';
            break;
        case 47:
            $file = 'templates/tmp/scoring-report.pdf';
            break;
        case 555:
            $file = 'templates/tmp/credit-report-agent.pdf';
            break;
    }
    
    file_put_contents($file, $pdfString);
    
    if (file_exists($file))
        {
            header('Content-Description: File Transfer');
            header('Content-Type: application/pdf');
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
}
