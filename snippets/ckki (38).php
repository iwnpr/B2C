<?php
$url ='https://b2c.rs-cb.ru/v1/Service(1)/Reports?api-version=1.0';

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
    $response = $error['message'];
}

foreach($response['value'] as $report)
{
    $result = $result.
            '<tr data-v-c85b6dee="" class="">
                <td data-v-c85b6dee="">
                    <strong data-v-c85b6dee="" class="second-font">'.date("d.m.Y", strtotime($report['date'])).' </strong>'
                    .date("H:i:s", strtotime($report['date'])).
                '</td>
                <td data-v-c85b6dee="">
                    <span data-v-c85b6dee="" class="payment-status">'.$report['brief']['statusTitle'].'</span>
                </td>
                <td data-v-c85b6dee="">Запрос списка кредитных бюро</td>
                <td data-v-c85b6dee="">
                    <div data-v-c85b6dee="" class="page-row page-row_no-wrap page-row_small2">
                        <div data-v-c85b6dee="" class="page-cell page-cell_small2">
                            <a data-v-c85b6dee="" href="/download-report?watch-id='.$report['id'].'" class="download-link" download>
                                <span data-v-c85b6dee="" class="download-link__text">&#xe900;</span>
                            </a> <!---->
                        </div>
                        <div data-v-c85b6dee="" class="page-cell page-cell_small2">
                            <a data-v-c85b6dee="" href="/report-detail?watch-id='.$report['id'].'" class="watch-link">
                                <span data-v-c85b6dee="" class="watch-link__text">&#xe912;</span>
                            </a> <!---->
                        </div>
                    </div>
                </td>
            </tr>';
}       

return $result;