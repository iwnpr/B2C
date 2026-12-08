<?php
$url ='Manage/GetPayments';
$html ='';

if($_SESSION['manage']['identified'])
{
    $response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));
}

if ($_SESSION['header'] == '401') 
{
    $modx->sendRedirect('/'); 
    return '';
}

// $payment['paimentDescription'] HACK - нужно менять в B2C!
if(!empty($response['value']))
{
    foreach($response['value'] as $payment)
    {
        if($payment['paySum'] != 0)
        {
            $html .= '<tr> 
                      <td>'.($payment['paimentDescription'] == 'Кредитный скоринг' ? 'Индивидуальный рейтинг' : $payment['paimentDescription']).'</td>
                      <td>
                        <div class="table-td">
                          <div class="date">'.date("d.m.Y", strtotime($payment['payDateTime'])).'</div>
                          <div class="time">'.date("H:i:s", strtotime($payment['payDateTime'])).'</div>
                        </div>
                      </td>
                      <td>
                        <div class="status"> <img src="/templates/img/svg/checked.svg" alt=""></div>
                      </td>
                      <td>
                        <div class="price">'.$payment['paySum'].' <span>₽</span></div>
                      </td>
                   </tr>';
        }
    }
}

return $html;