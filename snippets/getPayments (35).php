<?php
$url ='https://b2c.rs-cb.ru/v1/Manage/GetPayments?api-version=1.0';
$options = array(
        'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'ignore_errors' => true
        ),
        'ssl' => array(
            'verify_peer' => false,
            'verify_peer_name' => false,
            )
);
    
$response = $modx->runSnippet('sendRequest',array(
        'url_path' => $url,
        'settings' => $options
        ));

foreach($response['value'] as $payment)
{
    $result = $result.
            '<tr data-v-652aa09a="">
                <td data-v-652aa09a="">'.
                    $payment['paimentDescription']
                .'</td>
                <td data-v-652aa09a="">
                    <strong data-v-652aa09a="" class="second-font">'.date("d.m.Y", strtotime($payment['payDateTime'])).'</strong>
                    <br data-v-652aa09a="">'.date("H:i:s", strtotime($payment['payDateTime'])).
                '</td>
                <td data-v-652aa09a="">
                    <span data-v-652aa09a="" class="payment-status"></span>
                </td>
                <td data-v-652aa09a="">
                    <strong data-v-652aa09a="" class="second-font large-font">'.$payment['paySum'].'&nbsp;₽</strong>
                </td>
            </tr>';
            }

return $result;