<?php
$result ='';
$html ='';

if (isset($_GET['result']))
    $result = $_GET['result'];

$dateChange = '2022-04-21T21:15:00'; //Дата изменения расчета скоринга
$dateScore = '2022-08-05T16:00:00'; //Еще одна дата изменения расчета скоринга
$dateTimeScore = '2022-11-16T15:40:00'; //Еще одна дата изменения расчета скоринга
$service;

//Получим данные о сервисе service(47)
if(!isset($_SESSION['services']['47']))
{
    $url ='Service(47)';
    $service = $modx->runSnippet('send-request', array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',
        ));
}
else
{
    $service = $_SESSION['services']['47'];
}

//Проверим code ответа
if ($_SESSION['header'] == '401') 
{
    $modx->sendRedirect('/'); 
    return false;
}

/*-------------------------Старые данные--------------------------------*/
//Детализация отчета по кредитному скорингу
if ($guid != '')
{
    $url ='Service(47)/Reports('.$guid.')';
    $response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',));
    
    switch ($_SESSION['header'])
    {
        case '400': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Запрашиваемый отчет не существует</div></div></div></div></section>';
        case '401': $modx->sendRedirect('/'); return '';
        case '404': return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Для данного GUID информация не найдена. Возможно, GUID не соответствует id</div></div></div></div></section>';
    }
    
    if ($_SESSION['header'] == '200')
    {
        $colorArr = array("#089d39", "#8bbf4c", "#f0c230", "#ff9810", "#e7453a");
        $statusArr = array("Отлично", "Хорошо", "Удовлетворительно", "Плохо", "Очень плохо");
        $status = "";
        $chartValue = array('','','');
        $oldChart = false;
        
        //Старая версия расчета
        if ($response['date'] < $dateChange)
        {
            $oldChart = true;
            switch ($response['brief']['score'])
            {
                case ($response['brief']['score'] > 490):
                    $angle = $response['brief']['score']/620 * 180;
                    $color = $colorArr[1];
                    $status = $statusArr[1]; 
                    break;
                case ($response['brief']['score'] > 450 && $response['brief']['score'] <= 490):
                    $angle = $response['brief']['score']/490 * 144;
                    $color = $colorArr[2];
                    $status = $statusArr[2]; 
                    break;
                case ($response['brief']['score'] > 430 && $response['brief']['score'] <= 450):
                    $angle = $response['brief']['score']/450 * 108;
                    $color = $colorArr[3];
                    $status = $statusArr[3]; 
                    break;
                case ($response['brief']['score'] > 385 && $response['brief']['score'] <= 430):
                    $angle = $response['brief']['score']/430 * 72;
                    $color = $colorArr[4];
                    $status = $statusArr[4]; 
                    break;
                case ($response['brief']['score'] <= 385):
                    $angle = $response['brief']['score']/385 * 36;
                    $color = $colorArr[5];
                    break;
            }
                
            //$angle = ceil(($response['brief']['score']/620)*180);                
        }
        
        //Новая версия расчета
        if ($response['date'] > $dateChange and $response['date'] <= $dateScore)
        {
            $chartValue = array('578','739','900');
            switch ($response['brief']['score'])
            {
                case ($response['brief']['score'] > 900):
                    $color = $colorArr[0];
                    $angle = $response['brief']['score']/999 * 180;
                    $status = $statusArr[0]; 
                    break;
                case ($response['brief']['score'] > 739 && $response['brief']['score'] <= 900):
                    $color = $colorArr[1];
                    $angle = $response['brief']['score']/920 * 162;
                    $status = $statusArr[1]; 
                    break;
                case ($response['brief']['score'] > 579 && $response['brief']['score'] <= 739):
                    $color = $colorArr[2];
                    $angle = $response['brief']['score']/782 * 108;
                    $status = $statusArr[2]; 
                    break;
                case ($response['brief']['score'] < 579):
                    $color = $colorArr[4];
                    $angle = $response['brief']['score']/642 * 54;
                    $status = $statusArr[3]; 
                    break;
            }
        }
        
        //Новая версия расчета
        if ($response['date'] > $dateScore and $response['date'] <= $dateTimeScore )
        {
            $chartValue = array('642','782','920');
            switch ($response['brief']['score'])
            {
                case ($response['brief']['score'] > 919):
                    $color = $colorArr[0];
                    $angle = $response['brief']['score']/999 * 180;
                    $status = $statusArr[0]; 
                    break;
                case ($response['brief']['score'] > 782 && $response['brief']['score'] <= 920):
                    $color = $colorArr[1];
                    $angle = $response['brief']['score']/920 * 162;
                    $status = $statusArr[1];
                    break;
                case ($response['brief']['score'] > 641 && $response['brief']['score'] <= 782):
                    $color = $colorArr[2];
                    $angle = $response['brief']['score']/782 * 108;
                    $status = $statusArr[2];
                    break;
                case ($response['brief']['score'] < 642):
                    $color = $colorArr[4];
                    $angle = $response['brief']['score']/642 * 54;
                    $status = $statusArr[3];
                    break;
            }
        }
        
        //Новая версия расчета
        if ($response['date'] > $dateTimeScore)
        {
            $chartValue = array('355','618','881');
            switch ($response['brief']['score'])
            {
                case ($response['brief']['score'] > 881):
                    $color = $colorArr[0];
                    $angle = $response['brief']['score']/999 * 180;
                    $status = $statusArr[0];
                    break;
                case ($response['brief']['score'] > 618 && $response['brief']['score'] <= 881):
                    $color = $colorArr[1];
                    $angle = $response['brief']['score']/881 * 162;
                    $status = $statusArr[1];
                    break;
                case ($response['brief']['score'] > 355 && $response['brief']['score'] <= 618):
                    $color = $colorArr[2];
                    $angle = $response['brief']['score']/618 * 108;
                    $status = $statusArr[2];
                    break;
                case ($response['brief']['score'] <= 355):
                    $color = $colorArr[4];
                    $angle = $response['brief']['score']/355 * 54;
                    $status = $statusArr[3];
                    break;
            }
        }
        
        $html .= '<section class="section"> 
              <div class="l-default">
                <h1 class="section__title title title--h1">Детализация индивидуального рейтинга</h1>
                <div class="section__content">
                  <div class="section__items">
                    <div class="section__subtitle section__subtitle">«<strong>[[*longtitle]]</strong>[[*description]]</div>
                    <div class="section__text section__text">
                      <p>[[*introtext]]</p>
                    </div>
                    <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                    <div style="min-width: 374px; background: #fff;padding: 40px;font-size: 25px;border-top: 2px solid;border-color: #84b143;border-radius: 10px 10px 0 0;">'.$status.'</div></div>
                    <div class="swiper-wrapper" style="display: flex;transform: translate3d(0px, 0px, 0px);background: #fff;height: 250px;padding: 40px 0 40px;justify-content: center;border-bottom: 2px solid;border-color: #84b143;border-radius: 0 0 10px 10px;">';
    
        if($oldChart)
        {
            $html .= '<ul class="chart-scores-OLD">
                      <li>
                        <span>0</span>
                      </li>
                      <li>
                        <span>385</span>
                      </li>
                      <li>
                        <span>430</span>
                      </li>
                      <li>
                        <span>450</span>
                      </li>
                      <li>
                        <span>490</span>
                      </li>
                      <li>
                        <span>620</span>
                      </li>
                      <div style="display: flex;align-items: center;justify-content: center;">
                            <span class="chart-arrow" style="transform: translate(-50%,175px) rotate('.$angle.'deg);"></span>
                            <span class="chart-score" style="box-shadow: 0 0 10px '.$color.';">'.$response['brief']['score'].'</span>
                        </div>
                    </ul>';
        }
        else
        {
           $html .= '<ul class="chart-scores">
                  <li>
                    <span>1</span>
                  </li>
                  <li>
                    <span>'.$chartValue[0].'</span>
                  </li>
                  <li>
                    <span>'.$chartValue[1].'</span>
                  </li>
                  <li>
                    <span>'.$chartValue[2].'</span>
                  </li>
                  <li>
                    <span>999</span>
                  </li>
                  <div style="min-width: 350px;display: flex;align-items: center;justify-content: center;">
                        <span class="chart-arrow" style="transform: translate(-50%,175px) rotate('.$angle.'deg);"></span>
                        <span class="chart-score" style="box-shadow: 0 0 10px '.$color.';">'.$response['brief']['score'].'</span>
                    </div>
                </ul>';
        }
                      
        $html .= '
                </div>
              </div>';
    }
}
else
{
    /*---------------------Контент страницы с таблицей------------------------*/
    //Запрос списка скоринговых отчетов
    //Если orderRequired = true, то закажем услугу
    if ($result == 'success')  
    {
        if ($service['orderRequired'])
        {
            if (is_null($_SESSION['credit-score']) || (strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['credit-score'])) > 60)
            {
                $_SESSION['credit-score'] = date('d.m.Y H:i:s');
                $url ='Service(47)/Order';
                $response = $modx->runSnippet('send-post-request',array(
                        'url_path' => $url,
                        'json' => true,
                        'body' => "{}"));
                
                switch ($_SESSION['header'])
                {
                    case '401': $modx->sendRedirect('/'); return '';
                    //case '400': $modx->sendRedirect('support/error');  
                }
                $modx->runSnippet('UpdSessionSrv');
                sleep(10);
            }
        }
    }
    
    $url ='Service(47)/Reports';
    $response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET',));
    
    //Проверка авторизации пользователя
    switch ($_SESSION['header'])
    {
        //case '204': $modx->sendRedirect('support/ok');
        case '401': $modx->sendRedirect('/'); return '';
        //case '424': $modx->sendRedirect('support/error');  
    }
    
    $response = $response['value'];
    array_multisort(array_column($response, 'date'), SORT_DESC, $response);
    $titleArray = array('Отлично', 'Хорошо', 'Удовлетворительно', 'Плохо');
    $colorClassArray = array('best', 'good', 'normal', 'satisfactorily');
    
    
    $html .='<section class="section"> 
              <div class="l-default">
                <h1 class="section__title title title--h1">[[*longtitle]]</h1>
                <div class="section__content">
                  <div class="section__items">
                    <div class="section__subtitle section__subtitle"><strong>«[[*longtitle]]»</strong>[[*description]]</div>
                    <div class="section__text section__text">
                      <p>[[*introtext]]</p>
                        </div>
                        <div class="swiper-container section__table-slider table-slider swiper-container-initialized swiper-container-horizontal swiper-container-pointer-events swiper-container-free-mode">
                      <div class="swiper-wrapper">
                        <table class="section__table table swiper-slide swiper-slide-active">
                            <thead> 
                                <tr> 
                                  <td>Дата создания отчета</td>
                                  <td>Скачать</td>
                                </tr>
                            </thead>
                        <tbody>';
    
    //<td>Баллы</td>
    //<td>Значение баллов</td>
    
    $count = 0; 
    foreach($response as $report)
    {
        /*
            В кредитном скоринге вносились изменения.
            В зависимости от даты скоринговый балл рассчитывается по разному, 
            соответственно классы и статусы отличаются.
        */
        
        //До 2022-04-21 21:15:00
        if ($report['date'] < $dateChange)
            switch ($report['brief']['score'])
            {
                case ($report['brief']['score'] > 490): $title= $titleArray[0]; $colorClass = $colorClassArray[0]; break;
                case ($report['brief']['score'] > 450): $title= $titleArray[1]; $colorClass = $colorClassArray[1]; break;
                case ($report['brief']['score'] > 430): $title= $titleArray[2]; $colorClass = $colorClassArray[2]; break;
                case ($report['brief']['score'] < 385): $title= $titleArray[3]; $colorClass = $colorClassArray[3]; break;
            }
        
        //С 2022-04-21 21:15:00 по 2022-08-05 16:00:00 включительно
        if ($report['date'] > $dateChange and $report['date'] <= $dateScore)
            switch ($report['brief']['score'])
            {
                case ($report['brief']['score'] > 900): $title= $titleArray[0]; $colorClass = $colorClassArray[0]; break;
                case ($report['brief']['score'] > 739): $title= $titleArray[1]; $colorClass = $colorClassArray[1]; break;
                case ($report['brief']['score'] > 579): $title= $titleArray[2]; $colorClass = $colorClassArray[2]; break;
                case ($report['brief']['score'] < 579): $title= $titleArray[3]; $colorClass = $colorClassArray[3]; break;
            }
    
        //С 2022-08-05 16:00:00 по 2022-11-16 15:40:00 включительно
        if ($report['date'] > $dateScore and $report['date'] <= $dateTimeScore )    
            switch ($report['brief']['score'])
            {
                case ($report['brief']['score'] > 919): $title= $titleArray[0]; $colorClass = $colorClassArray[0]; break;
                case ($report['brief']['score'] > 782): $title= $titleArray[1]; $colorClass = $colorClassArray[1]; break;
                case ($report['brief']['score'] > 641): $title= $titleArray[2]; $colorClass = $colorClassArray[2]; break;
                case ($report['brief']['score'] < 641): $title= $titleArray[3]; $colorClass = $colorClassArray[3]; break;
            }
        
        //С 2022-11-16 15:40:00 по настоящее время
        if ($report['date'] > $dateTimeScore)
            switch ($report['brief']['score'])
            {
                case ($report['brief']['score'] > 881): $title= $titleArray[0]; $colorClass = $colorClassArray[0]; break;
                case ($report['brief']['score'] > 618): $title= $titleArray[1]; $colorClass = $colorClassArray[1]; break;
                case ($report['brief']['score'] > 355): $title= $titleArray[2]; $colorClass = $colorClassArray[2]; break;
                case ($report['brief']['score'] < 355): $title= $titleArray[3]; $colorClass = $colorClassArray[3]; break;
            }
    
        if (!$report['brief']['score']) $title= "Загрузка";
        
        $count += 1;
        $count <= 3 ? $html = $html.'<tr>' : $html = $html.'<tr class="hidden-row">';
        
        /*
        <td>
                    <div class="table-td">
                      <div class="score">'.$report['brief']['score'].'</div>
                    </div>
                  </td>
                  <td>
                    <div class="table-td">
                      <div class="status '.$colorClass.'">'.$title.'</div>
                  </td>
                  
                  
                  
                  <div class="icon">
                                    <a href="/credit-score?watch-id='.$report['id'].'">
                                        <svg class="ico ico-mono-visible">
                                            <use xlink:href="/templates/img/sprite-mono.svg#ico-mono-visible"></use>
                                        </svg>
                                    </a>
                                </div>
        */
        
        
        //Запись в таблице с отчетами
        $html .= '<td> 
                    <div class="table-td">
                      <div class="date">'.date("d.m.Y", strtotime($report['date'])).'</div>
                      <div class="time">'.date("H:i:s", strtotime($report['date'])).'</div>
                    </div>
                  </td>
                  
                    <td>
                        <div class="table-td">
                            <div class="icons">
                                <div class="icon">
                                    <a href="/download-file?service=47&watch-id='.$report['id'].'">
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
    
    //Конец таблицы и контента
    $html .=    '</tbody>
                </table>
              </div>';
              
      if ($count > 3)
        $html .= 
            '<div>
                <div class="hidden-row__shown">Показано&nbsp;<span style="color:#84b143">3</span>&nbsp;из&nbsp;'.$count.'</div>
                <a href="#" class="js-show-more-row"><span class="btn-type1__text">Показать еще</span></a>
            </div>';
              
   $html .=  '</div>
          </div>';
}

/*---------------------Правый блок------------------------*/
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


$html .= '<div class="section__sidebar">
            '.($service['available'] ? 
                    (is_null($service['paid']) && $service['refreshTime'] == 0 ?
                    '<div class="section__get">
                        <a class="section__get-btn btn" href="payment/credit-scoring">Заказать рейтинг</a>
                        <a class="section__get-btn btn" href="templates/document/score_example.pdf">Скачать пример</a>
                            </div>
                            [[$promo-block]]
                          </div>
                        </div>
                      </div>
                    </section>'
                    :
                    '<div class="section__get">
                        <a class="section__get-btn btn" href="payment/credit-scoring">Получить</a>
                        <!--<div class="section__get-message">Услуга оплачена</div>
                        <div class="section__get-message">'.date("d.m.Y", strtotime($service['paid'])).'</div>-->
                        <a class="section__get-btn btn" href="templates/document/score_example.pdf">Скачать пример</a>
                        </div>
                        [[$promo-block]]
                      </div>
                    </div>
                  </div>
                </section>')
            :
            '<div class="section__get">
                <a class="section__get-btn btn" disabled href="">Заказать рейтинг</a> 
                <div class="section__get-message">Данная услуга неактивна</div>
            </div>
            [[$promo-block]]
          </div>
        </div>
      </div>
    </section>');

return $html;