<?php
$url ='https://b2c.rs-cb.ru/v1/Service(11)/Reports('.$guid.')/Format(1)/$value?api-version=1.0';

//$url = 'https://b2c.rs-cb.ru/v1/Service(11)/Reports(9a30bdbd-5425-4d93-acfb-3d5b970c429a)/Format(1)/$value?api-version=1.0';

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
    $sXml = file_get_contents($url, false, $context);

    file_put_contents('templates/xslt/creditreport.xml', $sXml);
    
    /*
    libxml_use_internal_errors(true);

    $xslt = file_get_contents('templates/xslt/creditreport.txt');


    $xml = new DOMDocument;
    $xml->load('templates/xslt/creditreport.xml');
    
    $xsl = new DOMDocument;
    $xsl->load('templates/xslt/creditreport.txt');
    
    // Настройка преобразования
    $proc = new XSLTProcessor();
    
    if (!$proc->hasExsltSupport()) 
    {
        die('EXSLT support not available');
    }
    
    $proc->registerPHPFunctions();
    
    $proc->importStyleSheet($xsl); // добавление стилей xsl
    
    //return $proc->transformToXML($xml);
    
    //return var_dump(libxml_get_errors());
    
    return $proc->transformToXML($xml);
    
    //return $sXml;
    
    //return $xslt;

   

    return $xslt->transformToXML($XML);
    */
    
    system("mono "."templates/xslt/transform.exe templates/xslt/creditreport.xml templates/xslt/creditreport.xsl templates/xslt/creditreport.html");
          
    return file_get_contents('templates/xslt/creditreport.html');    

}
catch (Exception $error)
{
    return $error['message'];
}


return $xslt->transformToXML($XML);//file_get_contents('templates/tmp/credit-report.html', true);