<?php
$url ='https://b2c.rs-cb.ru/v1/Manage/AgentsReports?api-version=1.0';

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
    $response = $modx->runSnippet('sendRequest',array(
        'url_path' => $url,
        'settings' => $options
        ));
}
catch (Exception $error)
{
    $rsponse = $error['message'];
}


foreach($response['value'] as $report)
{
    $result = $result.
                '<tr data-v-e26d6e96="">
                    <td data-v-e26d6e96="">
                        <strong data-v-e26d6e96="" class="second-font">'.date("d.m.Y", strtotime($report['reportDate'])).'</strong>'.
                        date("H:i:s", strtotime($report['reportDate'])).
                    '</td>
                    <td data-v-e26d6e96="">'.$report['agentName'].'</td>
                    <td data-v-e26d6e96="">
                        <strong data-v-e26d6e96="" class="second-font">'.$report['reportId'].'</strong>
                    </td>
                    <td data-v-e26d6e96="">
                        <div data-v-e26d6e96="" title="'.$report['agentName']['description'].'" class="page-row page-row_no-wrap page-row_small2 inblock">
                            <div data-v-e26d6e96="" class="page-cell page-cell_small2">
                                <a data-v-e26d6e96="" download="" href="/api/?method=personal.agentreport.download&amp;id=200231744&amp;type=0" target="_blank" class="download-link">
                                    <span data-v-e26d6e96="" class="download-link__text">&#xe912;</span>
                                </a>
                            </div>
                        </div>
                    </td>
                    <td data-v-e26d6e96=""><!----></td>
                    <td data-v-e26d6e96=""><!----></td>
                </tr>';
}
            
return $result;