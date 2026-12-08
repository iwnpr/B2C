<?php
$html = '';

if ($guid != '')
{
    if ($ok != 1)
    {
        $url ='Identification/Esia/UserData('.$guid.')';
        
        $response = $modx->runSnippet('send-request',array(
            'url_path' => $url,
            'json' => true,
            'method' => 'GET',
            ));
        
        
        $error = '';
        switch (isset($_SESSION['header']) ? $_SESSION['header'] : '')
        {
            case '200': break;
            case '400': $error = 'Ошибка в предоставленных данных'; break;
            case '401': $modx->sendRedirect(''); return '';
            case '404':
                $error = is_array($response) && isset($response['error']) && is_array($response['error'])
                    && isset($response['error']['message']) && is_string($response['error']['message']) && trim($response['error']['message']) !== ''
                    ? $response['error']['message']
                    : 'По предоставленным данным идентификация невозможна';
                break;
            default: $error = 'Не удалось обработать ответ сервиса идентификации'; break;
        }

        if ($error !== '')
        {
            return '<div data-v-37f0230e="" class="child-view page-width">
                <h1 data-v-37f0230e="">[[*longtitle]]</h1> 
                <div data-v-37f0230e="" class="page-col-mw950">
                    <div data-v-37f0230e="" class="page-col-mw950">
                        <h2 data-v-37f0230e="">'.htmlspecialchars($error, ENT_QUOTES, 'UTF-8').'</h2>
                    </div>
                </div>
            </div>';
        }
        
        $html = $html.
            '<div class="l-default">
                <h1 class="section__title title title--h1">[[*longtitle]]</h1> 
                <h4>
            		Портал gosuslugi.ru передал данные для Вашей идентификации &nbsp;&nbsp;
            		<svg width="18" height="18" viewBox="0 0 18 18">
            			<path data-v-37f0230e="" fill="#36a846" d="M18 8.998A9.004 9.004 0 0 1 8.998 18C4.028 18 0 13.968 0 8.998A8.998 8.998 0 0 1 8.998 0C13.968 0 18 4.029 18 8.998zm-4.902-3.835a.941.941 0 0 0-.705.27l-4.37 4.372-1.925-2.011a.928.928 0 0 0-.708-.268.936.936 0 0 0-.63.268.947.947 0 0 0-.268.63.93.93 0 0 0 .267.708l2.593 2.679a.947.947 0 0 0 1.338 0l5.04-5.042a.93.93 0 0 0 .27-.705.938.938 0 0 0-.27-.63.932.932 0 0 0-.632-.27z"></path>
            		</svg>
            	</h4>
            	<div class="personal__table">
            	    <div class="personal__table-top">
            	    
            			<div class="personal__table-title">
            				Данные по умолчанию
            			</div>
            			<a class="personal__item-question" href="">
            			  <svg class="ico ico-mono-question">
            				<use xlink:href="img/sprite-mono.svg#ico-mono-question"></use>
            			  </svg>
            			</a>
            		</div>
            	
            	    <div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Фамилия</strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.$response['lastName'].'</strong>
            			</div>
            		</div>
            		
                	<div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Имя</strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.$response['firstName'].'</strong>
            			</div>
            		</div>
            		
            		<div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Отчество</strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.$response['middleName'].'</strong>
            			</div>
            		</div>
            		
            		<div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Дата рождения</strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.date("d.m.Y", strtotime($response['birthDate'])).'</strong>
            			</div>
            		</div>
            		
            		<div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Серия паспорта</strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.$response['docSeria'].'</strong>
            			</div>
            		</div>
            		<div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Номер паспорта</strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.$response['docNumber'].'</strong>
            			</div>
            		</div>                    
            		<div class="personal__table-items">
            			<div class="personal__table-item">
            				<strong>Дата выдачи паспорта </strong>
            			</div>
            			<div class="personal__table-item">
            				<strong>'.date("d.m.Y", strtotime($response['docDate'])).'</strong>
            			</div>
            		</div>                     
            	</div>
            	<div style="display: flex;justify-content: space-around;flex-wrap: wrap;">
            		<a href="identification" class="section__message-btn btn btn--green" style="margin-top: 15px;">Это не мои данные</a> 
            		<a href="gos-identification-ok?guid='.$guid.'&ok=1" style="margin-top: 15px;" class="section__message-btn btn btn--green">Подтвердить данные</a>
            	</div>
            </div>';
    }
    else
    {
        $url = 'Identification/Esia/UserData('.$guid.')';

        $body = ['guid' => $guid];

        $postRequest = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => json_encode($body)
            ));
            
        $error = '';
        switch (isset($_SESSION['header']) ? $_SESSION['header'] : '')
        {
            case '204': $_SESSION['manage'] = ''; $modx->sendRedirect('services'); return '';
            case '400': $error = 'Ошибка в предоставленных данных'; break;
            case '401': $modx->sendRedirect('#'); return '';
            case '404':
                $error = is_array($postRequest) && isset($postRequest['error']) && is_array($postRequest['error'])
                    && isset($postRequest['error']['message']) && is_string($postRequest['error']['message']) && trim($postRequest['error']['message']) !== ''
                    ? $postRequest['error']['message']
                    : 'По предоставленным данным идентификация невозможна';
                break;
            default: $error = 'Не удалось обработать ответ сервиса идентификации'; break;
        }
           
        
        $html = $html.
            '<div data-v-37f0230e="" class="child-view page-width">
                <h1 data-v-37f0230e="">[[*longtitle]]</h1> 
                <div data-v-37f0230e="" class="page-col-mw950">
                    <div data-v-37f0230e="" class="page-col-mw950">
                        <h2 data-v-37f0230e="">'.htmlspecialchars($error, ENT_QUOTES, 'UTF-8').'</h2>
                    </div>
                </div>
            </div>'; 

    }
}
    
else
{
    $html = $html.
        '<div data-v-37f0230e="" class="child-view page-width">
                <h1 data-v-37f0230e="">[[*longtitle]]</h1> 
                <div data-v-37f0230e="" class="page-col-mw950">
                    <div data-v-37f0230e="" class="page-col-mw950">
                        <h2 data-v-37f0230e="">Идентификация не пройдена</h2>
                    </div>
                </div>
            </div>';
}

return  $html;