<?php
$url ='Service(16)/Order';
        
$response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => json_encode(['orderMode' => 'delete-alert-subscription'])
            ));

if ($_SESSION['header'] == '401') 
{
    $modx->sendRedirect('/'); 
    return '';
}

return '<section class="alerts-tabs">
                <div class="l-default"> 
                    <h1 class="alerts-tabs__title title title--h1">[[*longtitle]]</h1> 
                    <div class="alerts-tabs__item active">
                	  <div class="alerts-tabs__item-top">
                		<div class="alerts-tabs__item-title">Услуга оповещений успешно отключена!</div>
                	  </div>
                	  <a class="btn btn--green" href="/services">На главную</a>
                    </div>
                 </div>
            </section>';