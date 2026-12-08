<?php
$result ='';
$html ='';
$service;

if(!isset($_SESSION['services']['16']))
{
    $url ='Service(16)';
    $service = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            ));
}
else
{
    $service = $_SESSION['services']['16'];
}

//Проверим code ответа
if ($_SESSION['header'] == '401') 
{
    $modx->sendRedirect('/'); 
    return false;
}

if ($result == 'success' && $service['orderRequired'])
{
    $url ='Service(16)/Order';
    
    if ($service['paid'] != '')
    {
        $body = ['orderMode' => 'extend-alert-subscription'];
    }
    else
    {
        $body = ['orderMode' => 'extend-alert-subscription'];
        $body += ['NotificationMethods' => 
        [
            'Sms' => $_SESSION['sms'], 
            'Email' => $_SESSION['mail']
        ]];
        $body += ['alerts' => 
        [
            'alertHumanFio' => $_SESSION['alertHumanFio'],
            'alertHumanDocument' => $_SESSION['alertHumanDocument'],
            'alertCntrOfor' => $_SESSION['alertCntrOfor'],
            'alertCntrClose' => $_SESSION['alertCntrClose'],
            'alertCntrStm' => $_SESSION['alertCntrStm'],   
            'alertCntrLimit' => $_SESSION['alertCntrLimit'],
            'alertCntrThresholdUtilAbsH' => $_SESSION['alertCntrThresholdUtilAbsH'],
            'alertCntrThresholdUtilAbsL' => $_SESSION['alertCntrThresholdUtilAbsL'],
            'humanTresholdUtilAbsH' => $_SESSION['humanTresholdUtilAbsH'],
            'humanTresholdUtilAbsL' => $_SESSION['humanTresholdUtilAbsL'],
            'alertCntrOverdueInc' => $_SESSION['alertCntrOverdueInc'],
            'alertCntrOverdueDec' => $_SESSION['alertCntrOverdueDec'],
            'alertHumanRequest' => $_SESSION['alertHumanRequest'],
            'alertHumanTrafficLightChange' => $_SESSION['alertHumanTrafficLightChange']
        ]];
                        
    }
    $response = $modx->runSnippet('send-post-request',array(
                'url_path' => $url,
                'json' => true,
                'body' => json_encode($body),
                ));
                
    $url ='Service(16)';
    $service = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));
    $modx->runSnippet('UpdSessionSrv');
}

    
$url ='Service(16)/Reports';

$response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));

/*-----------------------ТАБЛИЦА-----------------------*/
$html .= '<section class="report"> 
              <div class="l-default">
                <h1 class="section__title title title--h1">[[*longtitle]]</h1>
                <div class="section__content">
                  <div class="section__items">
                  
                    <div class="section__subtitle section__subtitle"> <strong>«[[*longtitle]]»</strong>[[*description]]</div>
                    <div class="section__text section__text"><p>[[*introtext]]</p></div>
                    <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                      <div class="swiper-wrapper">
                        <table class="section__table table swiper-slide swiper-slide-active">
                          <thead> 
                            <tr> 
                              <td>Оповещение</td>
                              <td>Дата</td>
                            </tr>
                            </thead>
                            <tbody>';
       
       
// if (empty($response['value'])) return $html;

$count=0;
foreach($response['value'] as $report)
{
    $count += 1;
    $count <= 10 ? $html = $html.'<tr data-v-5a5dbc3c="" class="visble-row">' : $html = $html.'<tr data-v-5a5dbc3c="" class="hidden-row">';
    
    $url ='Service(16)/Reports('.$report['id'].')';

    $notification = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));

    $brief = $notification['brief'];
    
    array_multisort(array_column($brief, 'date'), SORT_DESC, $brief);
    
    foreach($brief as $event)
    {
        $html .=
                '<tr>
                    <td>
                        '.$event['shortDescription'].'
                    </td> 
                    <td>
                        <strong>
                                '.date("d.m.Y H:i:s", strtotime($event['date'])).'
                        </strong>
                    </td>
                </tr>';
    }
   
}       

$html .='</tbody></table></div>';

if ($count > 10)
        $html .= 
            '<div>
                <div class="hidden-row__shown">Показано&nbsp;<span style="color:#84b143">10</span>&nbsp;из&nbsp;'.$count.'</div>
                <a href="#" class="js-show-more-row"><span class="btn-type1__text">Показать еще</span></a>
            </div>';

$html .='</div></div>';

if (!$_SESSION['manage']['identified'])
return $html.
            '<div class="section__sidebar">
                    <div class="section__get">
                    <div class="section__get-message">Пройдите идентификацию для доступа ко всем услугам.</div>
                      <a class="section__get-btn btn btn-red" href="account/identification">Идентификация</a>
                     </div>
                    [[$promo-block]]
                    </div>
                </div>
            </div>
        </section>';

if ($service['paid'] != '')
{
    return $html .= 
            '<div class="section__sidebar">
                <div class="section__get">
                    <div class="section__get-cost"> 
            		    <div class="section__get-message">Услуга оплачена</div>
                        <div class="section__get-message">'.date("d.m.Y", strtotime($service['paid'])).'</div>
                    </div>
                    <a class="section__get-btn btn btn--green" href="/payment/notifications">Настроить</a>
    	            <a class="section__get-btn btn" href="/delete-alert-subscription">Отключить</a>
                </div>
                [[$promo-block]]
              </div>
            </div>
          </div>
        </section>';
}
else 
{
   return $html .= 
        '<div class="section__sidebar">
            <div class="section__get">
                <div class="section__get-cost"> 
        		    <div class="section__get-cost--title">Стоимость услуги</div>
        		    <div class="section__get-cost--price">от <span>'.$_SESSION['services'][16]['cost'].'</span> ₽</div>
    	        </div>
    	        '.($_SESSION['services'][16]['cost'] == 0 ? '<a class="section__get-btn btn btn--green" href="/payment/notifications">Подключить</a>' : '').'
    	        [[-<a class="section__get-btn btn btn--green" href="/payment/notifications">Подключить</a>]]
            </div>
            [[$promo-block]]
          </div>
        </div>
      </div>
    </section>';
}

return $html;