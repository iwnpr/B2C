<?php
if (is_null($_SESSION['manage']['identified'])||(!$_SESSION['manage']['identified']))
    $modx->sendRedirect('account/identification');

if (!$_SESSION['services'][47]['available'])
  return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Данная услуга не активна</div></div><a class="btn btn--green" href="/services">На главную</a></div></div></section>';

//Получим данные о сервисе service(47)
$url ='Service(47)';
$responseService = $modx->runSnippet('send-request',array('url_path' => $url, 'json' => true, 'method' => 'GET', ));
    
//Проверим code ответа
if ($_SESSION['header'] == '401') {
    $modx->sendRedirect('/'); 
    return false;
}

/* 2 ШАГ.
    Если orderRequired = true или стоимость равна 0, то закажем услугу
*/
if($orderType != '')
{
    if ($responseService['orderRequired'] || $responseService['cost'] == 0)
    {
        if (!isset($_SESSION['credit-score']) || is_null($_SESSION['credit-score']) || ((strtotime(date('d.m.Y H:i:s')) - strtotime($_SESSION['credit-score'])) > 60))
        {
            $_SESSION['credit-score'] = date('d.m.Y H:i:s');
            $url ='Service(47)/Order';
        
            $response = $modx->runSnippet('send-post-request',array(
                    'url_path' => $url,
                    'json' => true,
                    'body' => "{}"
                    ));
        
            sleep(7);
        
            switch ($_SESSION['header'])
            {
                case '202': $modx->runSnippet('UpdSessionSrv'); $modx->sendRedirect('/credit-score');
                case '401': $modx->sendRedirect('/'); return '';
                case '400': $modx->sendRedirect('/services');  
            }
        }
        else
        {
            return '<section class="alerts-tabs"><div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1><div class="alerts-tabs__item active"><div class="alerts-tabs__item-top"><div class="alerts-tabs__item-title">Рейтинг формируется, пожалуйста дождитесь окончания выполнения предыдущего запроса.</div></div><a class="btn btn--green" href="/credit-score">Назад</a></div></div></section>';
        }
    }
}


$html = '<section class="alerts-tabs">
        	<div class="l-default"><h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1>
        			<div class="alerts-tabs__tabs">
        				<div class="alerts-tabs__tabs-content"><div class="alerts-tabs__tab"><span>1</span> Оформление</div>';
        					
$responseService['cost'] == 0 ? '' : $html .= '<div class="alerts-tabs__tab"><span>2</span> Оплата</div>';
		
$html .=  '</div>
        </div>
        <form id="payment" class="alerts-tabs__item-form form" method="post">
            <div class="alerts-tabs__item active">
            	<div class="alerts-tabs__item-top">
            		<div class="alerts-tabs__item-title">Оформление</div>
            	</div>
            	<div class="form__radios form__radios-row">
            		<div class="form__radio form__radio-row  active" style="width:fit-content;">
            		  <input type="radio" name="orderType" value="0" checked>
            		  <div class="form__radio-btn"></div>
            		  <div>Индивидуальный рейтинг ';
        
//Если стоимость КО 0 то отчет бесплатный и страницы с оплатой нет	  
if($responseService['cost'] == 0)
{
        $html .= '- бесплатно</div>
                    		</div>
                    	</div>
                    	<div class="alerts-tabs__item-top">
                            <div class="alerts-tabs__item-title"></div>
                        </div>
                    	<!--div class="form__checkboxes">
                                <div class="form__checkboxes-items">
                                    <div class="form__input form__checkbox">
                                      <input type="checkbox" required="required" name="agreement">
                                      <label class="form__checkbox-label" for="1">Прошу предоставить мне услугу индивидуальный рейтинг</label>
                                </div>
                            </div>
                        </div-->
                        <div class="form__btns">
                            <input type="submit" name="submit" value="Заказать" onclick="loading(this)" class="btn btn--green">
                        </div>
                    </div>
                    [[$paymentType]]
        	   </form>
    	</div>
    </section>';
}
else
{
  $html .='- '.$responseService['cost'] .'&nbsp;₽</div>
                		</div>
                	</div>
                	<div class="form__btns">
                		<a class="form__submit btn btn--prev" href="">Назад</a>
                		<a class="form__submit btn btn--green btn--next" href="">Далее</a>
                	</div>
                </div>
                [[$paymentType]]
    	   </form>
    	</div>
    </section>';
}

return  $html;