<?php
$result ='';

if($_SESSION['manage']['identified'])
{
    $url ='Manage/AgentsReports';
    $response = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            ));
}

//Вынести таблицу и проверить response на пустоту
 $result .= '<section class="section"> 
              <div class="l-default">
                <h1 class="section__title title title--h1">[[*longtitle]]</h1>
                <div class="section__content">
                  <div class="section__items">
                    <div class="section__subtitle section__subtitle"><strong>«[[*longtitle]]»</strong> - [[*description]]</div>
                    <div class="section__text section__text">
                      <p>[[*introtext]]</p>
                        </div>
                      
                      <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                          <div class="swiper-wrapper">
                            <table class="section__table table swiper-slide swiper-slide-active">
                                <thead> 
                                    <tr> 
                                      <td>Дата создания отчета</td>
                                      <td>Агент</td>
                                      <td>id</td>
                                      <td>Действия</td>
                                    </tr>
                                </thead>
                            <tbody>';

if(!empty($response['value']))
{
    foreach($response['value'] as $report)
    {
        $result.='<tr> 
                    <td>
                        '.($report['brief']['reportPaymentStatus']==1 ? '<div class="free">Бесплатно</div>' : '').'
                        <div class="table-td">
                          <div class="date">'.date("d.m.Y", strtotime($report['reportDate'])).'</div>
                          <div class="time">'.date("H:i:s", strtotime($report['reportDate'])).'</div>
                        </div>
                    </td>
                    <td>'.$report['agentName'].'</td>
                    <td>'.$report['reportId'].'</td>
                    
                    <td>'.
                    (!empty($report['reports'][0]) 
                    ?
                        '<div class="table-td">
                            <div class="icons">
                                <div class="icon" title="'.$report['reports'][0]['description'].'">
                                    <a href="/download-file?watch-id='.$report['reportId'].'&service=555">
                                      <svg class="ico ico-mono-upload">
                                        <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                      </svg>
                                    </a>
                                </div>
                            </div>
                        </div>'
                        :
                        (!empty($report['reports'][1]) 
                        ?
                            '<div class="table-td">
                                <div class="icons">
                                    <div class="icon" title="'.$report['reports'][1]['description'].'">
                                        <a href="/download-file?watch-id='.$report['reportId'].'&service=555">
                                          <svg class="ico ico-mono-upload">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                          </svg>
                                        </a>
                                    </div>
                                </div>
                            </div>'
                            :
                            (!empty($report['reports'][2]) 
                            ?
                                '<div class="table-td">
                                    <div class="icons">
                                        <div class="icon" title="'.$report['reports'][2]['description'].'">
                                            <a href="/download-file?watch-id='.$report['reportId'].'&service=555">
                                              <svg class="ico ico-mono-upload">
                                                <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                              </svg>
                                            </a>
                                        </div>
                                    </div>
                                </div>'
                            :
                                '</td>')));
                '</tr>';
    }
}

if (empty($response['value'])) return $result.'</tbody>
                                            </table>
                                        </div>
                                    </div>
                                </div>
                            <div class="section__sidebar">
                            [[$promo-block]]
                          </div>
                        </div>
                      </div>
                    </section>';

                            return  $result .='</tbody>
                                            </table>
                                        </div>
                                    </div>
                                </div>
                            <div class="section__sidebar">
                            [[$promo-block]]
                          </div>
                        </div>
                      </div>
                    </section>';