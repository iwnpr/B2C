<?php
if (!isset($_SESSION['documentData']))
{
    $url ='https://b2c.rs-cb.ru/v1/Support/Issues?api-version=1.0';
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


$response = $modx->runSnippet('sendRequest',array(
        'url_path' => $url,
        'settings' => $options
        ));

$_SESSION['documentData'] = $response['value'];

}

$key = array_search(true, array_column($_SESSION['documentData'], 'default'));

if ($all == 1) 
{
    if ($li==1)
        foreach($_SESSION['documentData'] as $person)
            $result=$result.'<li class="selected sel" style="">'.$person['seria'].' '.$person['number'].', выдан '.$person['Date'].'</li>';
    else
        foreach($_SESSION['documentData'] as $person)
            $result=$result.'<option data-v-35e240fe="" value="'.$person['id'].'">'.$person['seria'].' '.$person['number'].', выдан '.$person['date'].'</option>';
    return $result;
}

else if (!is_null($_SESSION['documentData']))
        return $_SESSION['documentData'][$key][$item];

    else '';//return $_SESSION['documentData'][$key]['seria'];