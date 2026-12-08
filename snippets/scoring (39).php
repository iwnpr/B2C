<?php
$url ='https://b2c.rs-cb.ru/v1/Service(47)/Reports?api-version=1.0';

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
            '<tr data-v-4f594b1c="">
                <td data-v-4f594b1c="">
                    <strong data-v-4f594b1c="" class="second-font">'.date("d.m.Y", strtotime($report['date'])).'</strong>
                    '.date("H:i:s", strtotime($report['date'])).'
                </td>
                <td data-v-4f594b1c="">'.$report['brief']['score'].'</td>
                <td data-v-4f594b1c="">'.$report['brief']['title'].'</td> 
                <td data-v-4f594b1c="">
                    <div data-v-4f594b1c="" class="page-row page-row_no-wrap page-row_small2">
                        <div data-v-4f594b1c="" class="page-cell page-cell_small2">
                            <a data-v-4f594b1c="" href="#" class="download-link">
                                <span data-v-4f594b1c="" class="download-link__text">&#xe900;</span>
                            </a>
                        </div>
                        <div data-v-4f594b1c="" class="page-cell page-cell_small2">
                            <a data-v-4f594b1c="" href="/services/credit-score?watch-id=041efb86-decc-412c-a82d-101db68c1d5b" class="watch-link">
                                <span data-v-4f594b1c="" class="watch-link__text">&#xe912;</span>
                            </a> <!---->
                        </div>
                    </div>
                </td>
            </tr>';
}       

return $result;