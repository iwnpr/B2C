<?php
$result ='';
$html ='';

if (isset($_GET['result']))
    $result = $_GET['result'];

/*--------------------Детализация по кредитному отчету------------------------*/
if ($guid != '')
{
    $options = array(
        'http' => array(
        'header'  => "Content-length: 0\r\n"."Content-type: application/pdf\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'content' => "",
        'ignore_errors' => true
        ),
    'ssl'=>array(
        'verify_peer' => false,
        'verify_peer_name' => false,
        )
    );
    
    $url = 'Service(11)/Reports('.$guid.')/Format(0)/$value';
    $url = 'https://b2c.rs-cb.ru/v1/'.$url.'?api-version=1.0';
    $context  = stream_context_create($options);
    $pdfString = file_get_contents($url, false, $context);
    
    switch ($_SESSION['header'])
    {
        case '400': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Запрашиваемый отчет не существует</div></div></div></div></section>';
        case '401': $modx->sendRedirect('/'); return '';
        case '404': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Услуга с указанным ID недоступна</div></div></div></div></section>';
    }
    
    header('Content-Type: application/pdf');
    header('Content-Length: ' . strlen($pdfString));
    header('Cache-Control: private, max-age=0, must-revalidate');
    header('Content-Transfer-Encoding: binary');
    header('Accept-Ranges: bytes');
    header('Pragma: public');
    header('Content-disposition: inline; filename="credit-report.pdf"');
    ini_set('zlib.output_compression','0');
    die($pdfString);
}
else
{
    $empty = true;
    $service;
   
    //Получим данные о сервисе service(11)
    $url ='Service(11)';
    $service = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));

    //Проверим code ответа
    if ($_SESSION['header'] == '401') 
    {
        $modx->sendRedirect('/'); 
        return false;
    }
    
    //Если переход осуществлен после оплаты и orderRequired = true, то закажем услугу
    if ($result == 'success' && $service['orderRequired'])
    {
        if (!isset($_SESSION['credit_report']) || is_null($_SESSION['credit_report']) || (strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['credit_report'])) > 60)
        {
            $_SESSION['credit_report'] = date('d.m.Y H:i:s');
           
            $url ='Service(11)/Order';
        
            $answer = $modx->runSnippet('send-post-request',array(
                    'url_path' => $url,
                    'json' => true,
                    'body' => "{}"
                    ));
            
            switch ($_SESSION['header'])
            {
                //case '204': $modx->sendRedirect('support/ok');
                case '401': $modx->sendRedirect('/'); return '';
                //case '400': $modx->sendRedirect('support/error');  
            }
            
            $modx->runSnippet('UpdSessionSrv');
            sleep(4);
            $modx->sendRedirect('/credit-report');
            return true;
        }
    }
    
    if($_SESSION['manage']['identified'])
    {
        $url ='Service(11)/Reports';
        $response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));
    }
    
    switch ($_SESSION['header'])
    {
        //case '204': $modx->sendRedirect('support/ok');
        case '401': $modx->sendRedirect('/'); return '';
        //case '424': $modx->sendRedirect('support/error');  
    }
    
    
    if (!empty($response['value']))
    {
        $response = $response['value'];
        array_multisort(array_column($response, 'date'), SORT_DESC, $response);
        $empty = false;
    }


    $rating['R'] = 'плохой';
    $raitingClass['R'] = 'satisfactorily';
    
    $rating['Y'] = 'хороший';
    $raitingClass['Y'] = 'good';
    
    $rating['G'] = 'отличный';
    $raitingClass['G'] = 'best';
    
    $rating['none'] = 'отсутствует';
    $raitingClass['none'] = 'none';
    
    $rating['request-only'] = 'Нет кредитной истории в Бюро, но есть запросы по данному субъекту';
    $raitingClass['request-only'] = 'request-only';
    

    /*---------------Таблица кредитных отчетов---------------*/
    
    $html .= '<section class="report"> 
                  <div class="l-default">
                        <h1 class="section__title title title--h1">[[*longtitle]]</h1>
                        <div class="section__content">
                          <div class="section__items">
                            <div class="section__subtitle section__subtitle"> <strong>«[[*longtitle]]»</strong>[[*description]]</div>
                            <div class="section__text section__text"> 
                              <p>[[*introtext]]</p>
                            </div>
                            
                            <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                              <div class="swiper-wrapper">
                                
                                <table class="section__table table swiper-slide swiper-slide-active">
                                  <thead> 
                                    <tr> 
                                      <td>Дата создания</td>
                                      <td>Действия</td>
                                    </tr>
                                  </thead>
                                  <tbody>';
                       
                       
    $count = 0;   
    if (!$empty)
    {
        foreach($response as $report)
        {
            $count += 1;
            $count <= 3 ? $html = $html.'<tr>' : $html = $html.'<tr class="hidden-row">';
            
            $html .='<td>
                            '.($report['brief']['reportPaymentStatus']==1 ? '<div class="free">Бесплатно</div>' : '').'
                            <div class="table-td">
                              <div class="date">'.date("d.m.Y", strtotime($report['date'])).'</div>
                              <div class="time">'.date("H:i:s", strtotime($report['date'])).'</div>
                            </div>
                        </td>
                        
                        <td>
                            <div class="table-td">
                                <div class="icons">
                                    <div class="icon">
                                        <a href="/download-file?watch-id='.$report['id'].'&service=11">
                                          <svg class="ico ico-mono-upload">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                          </svg>
                                        </a>
                                    </div>
                                    <div class="icon">
                                        <a href="/credit-report?watch-id='.$report['id'].'" target="_blank">
                                          <svg class="ico ico-mono-visible">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-visible"></use>
                                          </svg>
                                        </a>
                                    </div>
                              </div>
                            </div>
                        </td>
                    </tr>';
        }
    }
    
    $html .= '</tbody>
            </table>
          </div>';
          
    if ($count > 3)
        $html .= 
            '<div>
                <div class="hidden-row__shown">Показано&nbsp;<span style="color:#84b143">3</span>&nbsp;из&nbsp;'.$count.'</div>
                <a href="#" class="js-show-more-row"><span class="btn-type1__text">Показать еще</span></a>
            </div>';
          
    $html .= '</div>
        </div>';
    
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
    
        
    $html .= '<div class="section__sidebar">';
    
    if($service['available'])
    {
        if($service['paid'] == null && $service['refreshTime'] == 0)
        {
            $html .= '<div class="section__get">
                        <a class="section__get-btn btn" href="payment/credit-report">Получить отчет</a>
                        <a class="section__get-btn btn" href="templates/document/cr_example.pdf" target="_blank">Скачать пример</a>
                    </div>';
        }
        else if($service['refreshTime'] != 0)
        {
            $html .= '<div class="section__get">
                        <a class="section__get-btn btn" disabled href="">Формирование отчета</a>
                        <a class="section__get-btn btn" href="templates/document/cr_example.pdf" target="_blank">Скачать пример</a>
                    </div>';
        }
        else
        {
            if(!is_null($service['serviceSubscription']))
            {
                $html .= '<div class="section__get">
                		    <a class="section__get-btn btn" href="/credit-report?result=success">Заказать отчёт</a> 
                		    <div class="section__get-message">По подписке</div>
                         </div>'; 
            }
            else
            {
                $html .= '<div class="section__get">
                		    <a class="section__get-btn btn" href="/credit-report?result=success">Заказать отчёт</a> 
                		    <div class="section__get-message">Услуга оплачена</div>
                            <div class="section__get-message">'.date("d.m.Y", strtotime($service['paid'])).'</div>
                         </div>';    
            }
        }
    }
    else
    {
        $html .= '<div class="section__get">
                  <a class="section__get-btn btn" disabled href="">Услуга недоступна</a>
                  <div class="section__get-message">Нет информации</div>
                  <a class="section__get-btn btn" href="templates/document/cr_example.pdf" target="_blank">Скачать пример</a>
                 </div>';
    }
    
    $html .= '[[$promo-block]]
              </div>
            </div>
        </div>
    </section>';
}

return $html;