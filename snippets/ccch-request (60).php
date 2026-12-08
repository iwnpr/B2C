<?php
$type['InquiryBKI'] = 'Запрос списка кредитных бюро';
$type['AnnulCode'] = 'Аннулировать код субъекта кредитной истории';
$type['ChangeCode'] = 'Сформировать или изменить код субъекта кредитной истории';
$type['ProvisionalCode'] = 'Сформировать дополнительный код субъекта кредитной истории';
$result ='';
$html ='';
$service;


if (isset($_GET['result'])) 
{
    $result = $_GET['result'];
}

$html .= '<section class="section"> 
              <div class="l-default">
                <h1 class="section__title title title--h1">[[*longtitle]]</h1>
                <div class="section__content">
                  <div class="section__items">
                    <div class="section__subtitle section__subtitle"><strong>«[[*longtitle]]»</strong> [[*description]]</div>
                    <div class="section__text section__text">
                      <p>[[*introtext]]</p>
                    </div>
                    <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                      <div class="swiper-wrapper">
                        <table class="section__table table swiper-slide swiper-slide-active">
                            <thead> 
                                <tr> 
                                  <td>Дата создания отчета</td>
                                  <td>Статус</td>
                                  <td>Тип запроса</td>
                                  <td>Действия</td>
                                </tr>
                            </thead>
                        <tbody>';

if ($guid!='')
{
    $url ='Service(1)/Reports('.$guid.')/Format(1)/$value';

    $xmlString = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => false,
        'method' => 'GET',
        ));
    
    switch ($_SESSION['header'])
    {
        case '400': return 'Запрашиваемый отчет не существует'; 
        case '401': $modx->sendRedirect('/'); return '';
        case '404': return 'Услуга с указанным ID недоступна'; break;
        
    }
    
    if ($_SESSION['header'] == '200')
    {
        $xml = new \SimpleXMLElement($xmlString);
    
        $bkiList = '';
    
        if (count($xml->TBODY->ResData->BKIList->BKI) > 0)
        {
            foreach ($xml->TBODY->ResData->BKIList->BKI as $bkiItem)
            {
                switch ($bkiItem->BKINumber)
                {
                    
                    case '077-00003': $bkiLogo='bkinew/nbki-logo.svg'; break;
                    case '077-00009': $bkiLogo='bkinew/OKB-logo.svg'; break;
                    case '077-00010': $bkiLogo='bkinew/Ci.svg'; break;
                    case '078-00012': $bkiLogo='bkinew/logo-scoringbureaupng.png'; break;
                    case '077-00039': $bkiLogo='bkinew/tbki.svg'; break;
            
                    case '078-00029': $bkiLogo='7.png'; break;
                    case '077-00030': $bkiLogo='8.png'; break;
                    case '034-00033': $bkiLogo='9.png'; break;
                    
                    default : $bkiLogo='no_logo.svg'; break;
                }

                $bkiList .= '<tr> 
                                <td>
                                    <div><img src="/templates/img/bki/'.$bkiLogo.'" alt=""></div>
                                </td>
                                <td>
                                    <div>'.$bkiItem->BKIName.'</div>
                                </td>
                                <td>
                                    <div>'.$bkiItem->BKINumber.'<br>'.$bkiItem->BKIAddress.'</div>
                                </td>
                            </tr>';
            }
        }
    
    
        $html = '<section class="section"> 
                  <div class="l-default">
                    <h1 class="section__title title title--h1">Результат запроса в Центральный каталог кредитных историй</h1>
                    <div class="section__content">
                    
                    <div class="section__items" style="padding: 40px;background: #fff;">
                        [[-<div class="section__text section__text">На запрос информации о бюро кредитных историй, в которых хранится кредитная история субъекта, по следующим реквизитам:</div>]]
                        <div class="section__text section__text">На запрос "'.$type[(string)$xml->extended->result['request-type']].'" по следующим реквизитам:</div>
                        <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                                <div class="swiper-wrapper">
                                    <table class="section__table table swiper-slide swiper-slide-active">
                                      <thead> 
                                        <tr> 
                                          <td>Дата формирования</td>
                                          <td>ФИО</td>
                                          <td>Паспорт</td>
                                          <td>Дата выдачи паспорта</td>
                                        </tr>
                                      </thead>
                                        <tbody>
                                            <td>
                                                <div>'.$xml->THEADER->CreateDate.'</div>
                                            </td>
                                            <td>
                                                <div>'.$xml->TBODY->KeyData->KEYNP->LastName.' '.$xml->TBODY->KeyData->KEYNP->FirstName.' '.$xml->TBODY->KeyData->KEYNP->MiddleName.'</div>
                                            </td>
                                            <td>
                                                <div>'.$xml->TBODY->KeyData->KEYNP->DocNumber.'</div>
                                            </td>
                                            <td>
                                                <div>'.$xml->TBODY->KeyData->KEYNP->DocDelivDate.'</div>
                                            </td>
                                        </tbody>
                                    </table>
                                </div>
                            </div>
                        
                        <div class="section__text section__text" style="margin-top: 30px;">Автоматизированная система ЦККИ сообщила следующее:</div>
                        <div class="section__text section__text">'.$xml->TBODY->ResData->ResText.'</div>
                        
                        '.($bkiList == '' ? '' : '<div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                            <div class="swiper-wrapper">
                                <table class="section__table table swiper-slide swiper-slide-active">
                                  <thead> 
                                    <tr>
                                      <td colspan="2">Наименование бюро</td>
                                      <td>Описание</td>
                                    </tr>
                                  </thead>
                                      <tbody>
                                    '.$bkiList.'
                                    </tbody>
                                </table>
                            </div>
                            </div>').' 
                        
                          
                        [[--<div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                            <div class="swiper-wrapper">
                                <table class="section__table table swiper-slide swiper-slide-active">
                                  <thead> 
                                    <tr>
                                      <td colspan="2">Наименование бюро</td>
                                      <td>Описание</td>
                                    </tr>
                                  </thead>
                                      <tbody>
                                    '.$bkiList.'
                                    </tbody>
                                </table>
                            </div>
                        </div>]]
                        
                        
                    </div>
                    
                    <div class="section__sidebar">
                        <div class="section__get">
                            [[!--<a class="section__get-btn btn" href="/download-file?watch-id='.$guid.'&service=1">Скачать</a>--]]
                            <a class="section__get-btn btn" href="/templates/document/ckki_sample.pdf" target="_blank">Скачать пример</a>
                        </div>
                        [[$promo-block]]
                    </div>
                    
                </div>
            </div>';
        
        return $html;
    }
}
else
{
    if($_SESSION['manage']['identified'])
    {
        $url ='Service(1)';
        $service = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            ));
    }
    
    //Проверим code ответа
    
    if ($_SESSION['header'] == '401') 
    {
        $modx->sendRedirect('/'); 
        return false;
    }
    
    if (isset($_SESSION['ccch']) && $_SESSION['ccch'] != '')
    {
        //Если переадрессация с оплаты, то ?result=success и если orderRequired = true, то закажем услугу
        if ($result == 'success' || $service['orderRequired'])
        {
            if ($_SESSION['ccch-request'] == '' || ((strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['ccch-request'])) > 60))
            {
                $_SESSION['ccch-request'] = date('d.m.Y H:i:s', time());
                
                $url ='Service(1)/Order';
            
                $_SESSION['ccchCode'] != '' 
                ?
                    $body = ['requestType' => $_SESSION['ccch'], 'code' => $_SESSION['ccchCode']]
                :
                    $body = ['requestType' => $_SESSION['ccch']];
    
                $response = $modx->runSnippet('send-post-request',array(
                'url_path' => $url,
                'json' => true,
                'body' => json_encode($body),
                ));
                
                $_SESSION['ccchCode'] = '';
                $_SESSION['ccch'] = '';
                $modx->runSnippet('UpdSessionSrv');
                switch ($_SESSION['header'])
                {
                    case '401': $modx->sendRedirect('/');
                }
            }
        }
    }
   
    if($_SESSION['manage']['identified'])
    {
        $url ='Service(1)/Reports';
        $response = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            ));
    }
    
    $count = 0;
    if (!empty($response['value']))
    {
        $response = $response['value'];
        array_multisort(array_column($response, 'date'), SORT_DESC, $response);
        
        if (!empty($response))
        {
            
            foreach($response as $report)
            {
                $count += 1;
                $count <= 10 ? $html = $html.'<tr>' : $html = $html.'<tr class="hidden-row">';
                
                $html .=
                '<tr> 
                    <td>
                        <div class="table-td">
                          <div class="date">'.date("d.m.Y", strtotime($report['date'])).'</div>
                          <div class="time">'.date("H:i:s", strtotime($report['date'])).'</div>
                        </div>
                    </td>
                    
                    <td>
                        <div class="table-td">
                            '.($report['brief']['statusTitle'] == 'Выполнено'?'<div class="ccch">'.$report['brief']['statusTitle'].'</div>'
                            :
                             ($report['brief']['statusTitle'] == 'Обработка'?'<div class="ccch ccch-wait">'.$report['brief']['statusTitle'].'</div>'
                            :
                            '<div class="ccch">'.$report['brief']['statusTitle'].'</div>')).'
                        </div>
                    </td>
                    
                    
                    <td>
                        <div class="table-td">'.($report['brief']['requestType'] != '' ? $type[$report['brief']['requestType']] : '').'</div>
                    </td>
                    
                    <td>
                        <div class="table-td">
                                    <div class="icons">
                                '.($report['brief']['statusTitle']=='Выполнено'
                                ?
                                    '[[!--<div class="icon">
                                        <a href="/download-file?watch-id='.$report['id'].'&service=1">
                                          <svg class="ico-mono-upload">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                          </svg>
                                        </a>
                                    </div>]]
                                            
                                    <div class="icon">
                                        <a href="/ccch-request?watch-id='.$report['id'].'">
                                          <svg class="ico-mono-visible">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-visible"></use>
                                          </svg>
                                        </a>
                                    </div>'
                                :
                                    '[[!--<div class="icon__disabled">
                                        <a href="">
                                          <svg class="ico-mono-upload">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-upload"></use>
                                          </svg>
                                        </a>
                                    </div>]]
                                            
                                    <div class="icon__disabled">
                                        <a href="">
                                          <svg class="ico-mono-visible">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-visible"></use>
                                          </svg>
                                        </a>
                                    </div>').'
                            </div>
                        </div>
                    </td>
                </tr>';
            }
        }
    }
    
    if (!$_SESSION['manage']['identified']) {
                     return $html.'</tbody>
                                </table>
                            </div>
                        </div>
                    </div>
                    <div class="section__sidebar">
                        <div class="section__get">
                            <div class="section__get-message">Пройдите идентификацию для доступа ко всем услугам.</div>
                            <a class="section__get-btn btn btn-red" href="account/identification">Идентификация</a>
                        </div>
                        [[$promo-block]]
            	  </div>
        	  </div>
    	  </div>
      </section>';
    }
    
            $html.='</tbody>
                </table>
            </div>';
            
    if ($count > 10)
        $html .= 
            '<div>
                <div class="hidden-row__shown">Показано&nbsp;<span style="color:#84b143">10</span>&nbsp;из&nbsp;'.$count.'</div>
                <a href="#" class="js-show-more-row"><span class="btn-type1__text">Показать еще</span></a>
            </div>';
            
 $html.= '</div>
    </div>
    <div class="section__sidebar">
        '.($service['available'] 
        ? 
                (is_null($service['paid']) && $service['refreshTime'] == 0 ?
                            '<div class="section__get">
                                <a class="section__get-btn btn" href="/payment/ccch-request">Отправить запрос</a>
                                <a class="section__get-btn btn" href="/templates/document/ckki_sample.pdf" target="_blank">Скачать пример</a>
                            </div>
                            [[$promo-block]]
                          </div>
                        </div>
                      </div>
                    </section>'
                :
                        '<div class="section__get">
                            <a class="section__get-btn btn" href="/payment/ccch-request">Получить</a> 
                            <div class="section__get-message">Услуга оплачена</div>
                            <div class="section__get-message">'.date("d.m.Y", strtotime($service['paid'])).'</div>
                            <a class="section__get-btn btn" href="/templates/document/ckki_sample.pdf" target="_blank">Скачать пример</a>
                        </div>
                        [[$promo-block]]
                      </div>
                    </div>
                  </div>
                </section>')
            :
            '<div class="section__get">
                <a class="section__get-btn btn" disabled href="">Заказать скоринг</a> 
                <div class="section__get-message">Данная услуга неактивна</div>
                <a class="section__get-btn btn" href="/templates/document/ckki_sample.pdf" target="_blank">Скачать пример</a>
            </div>
            [[$promo-block]]
          </div>
        </div>
      </div>
    </section>');
    

    //Проверим code ответа

    if ($_SESSION['header'] == '401') 
    {
        $modx->sendRedirect('/'); 
        return false;
    }
}

return $html;