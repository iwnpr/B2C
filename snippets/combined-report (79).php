<?php
$url ='Service(34)/Reports';

$response = $modx->runSnippet('send-request',array(
    'url_path' => $url,
    'json' => true,
    'method' => 'GET',
    ));

if ($_SESSION['header'] == '401') {
    $modx->sendRedirect('/'); 
    return '';
}

if (!empty($response['value'])) {
    $response = $response['value'];
    array_multisort(array_column($response, 'date'), SORT_DESC, $response);
}
else 
  return ;

if (!empty($response))
{
    foreach($response as $report)
    {
        $html .= '<tr> 
                        <td>
                            <div class="table-td">
                              <div class="date">'.date("d.m.Y", strtotime($report['date'])).'</div>
                              <div class="time">'.date("H:i:s", strtotime($report['date'])).'</div>
                            </div>
                        </td>
                        
                        <td>
                            <div class="table-td">'.$report['brief']['statusTitle'].'</div>
                        </td>';
                        
        $url ='Service(34)/Reports('.$report['id'].')';
        $brief = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            )); 
                        
        $html .= '<td>
                    <div class="table-td">'.$brief['brief']['description'].'</div>
                </td>
                <td>
                    <div class="table-td">
                        <div class="icons">
                            <div class="icon">
                                <a href="/download-file?watch-id='.$report['id'].'&service=34">
                                  <svg class="ico ico-mono-upload">
                                    <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                  </svg>
                                </a>
                            </div>
                      </div>
                    </div>
                </td>
                </tr>';
    }
}

return $html;