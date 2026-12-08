<?php
$rating['R'] = 'плохой';
$rating['Y'] = 'хороший';
$rating['G'] = 'отличный';
$rating['none'] = 'отсутствует';
$rating['request-only'] = 'Нет кредитной истории в бюро';



$url ='https://b2c.rs-cb.ru/v1/Service(11)/Reports?api-version=1.0';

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
    $response = $response['value'];
    array_multisort(array_column($response, 'date'), SORT_DESC, $response);
}
catch (Exception $error)
{
    $response = $error['message'];
}

foreach($response as $report)
{
    $result = $result.
            '<tr data-v-5a5dbc3c="">
                <td data-v-5a5dbc3c="">'
                    .($report['brief']['reportPaymentStatus']==1?'<span data-v-5a5dbc3c="" class="free-label">Бесплатно</span>':'').
                    '<strong data-v-5a5dbc3c="" class="second-font">'.date("d.m.Y", strtotime($report['date'])).' </strong>'
                    .date("H:i:s", strtotime($report['date'])).
                '</td>
                <td data-v-5a5dbc3c="">'.(is_null($report['brief']['rating'])?'-':$rating[$report['brief']['rating']]).'</td>
                <td data-v-5a5dbc3c="">
                    <div>'.$report['brief']['currentDebit'][0]['amount'].' '.$report['brief']['currentDebit'][0]['currenсy'].'</div> 
                </td>
                <td data-v-5a5dbc3c="">'.($report['brief']['currentOverdueDebit']?'Есть':'-').'</td>
                <td data-v-5a5dbc3c="">'.$report['brief']['requestsCount'].'</td>
                <td data-v-5a5dbc3c="">
                    <div data-v-5a5dbc3c="" class="page-row page-row_no-wrap page-row_small2">
                        <div data-v-5a5dbc3c="" class="page-cell page-cell_small2">
                            <a data-v-5a5dbc3c="" href="#" class="download-link">
                                <span data-v-5a5dbc3c="" class="download-link__text">&#xe900;</span>
                            </a>
                        </div>
                        <div data-v-5a5dbc3c="" class="page-cell page-cell_small2">
                            <a data-v-5a5dbc3c="" href="/services/credit-report?watch-id='.$report['id'].'" class="watch-link">
                                <span data-v-5a5dbc3c="" class="watch-link__text">&#xe912;</span>
                            </a>
                        </div>
                    </div>
                </td>
            </tr>';
            
            
    

//.is_null($rating[$report['brief']['rating']])?'-':


    
}       

return $result;