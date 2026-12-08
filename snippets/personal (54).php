<?php
if (is_null($_SESSION['manage']['identified'])||(!$_SESSION['manage']['identified']))
    {
        $modx->sendRedirect('account/identification');
        return false;
    }

$url ='Manage/RequestNameData';

$response = $modx->runSnippet('send-request',array(
    'url_path' => $url,
    'json' => true,
    'method' => 'GET'
    ));

switch ($_SESSION['header'])
{
    case '424': $modx->sendRedirect('account/identification'); return '';; 
    case '401': $modx->sendRedirect('/'); return '';
}


$_SESSION['personalData'] = $response['value'];
$key = array_search(true, array_column($_SESSION['personalData'], 'default'));
$url ='Manage/RequestDocumentData';
$response = $modx->runSnippet('send-request',array('url_path' => $url,'json' => true,'method' => 'GET'));
    
switch ($_SESSION['header'])
{
    case '424': $modx->sendRedirect('account/identification'); return '';; 
    case '401': $modx->sendRedirect('/'); return '';
}
    
$_SESSION['documentData'] = $response['value'];
$keyDoc = array_search(true, array_column($_SESSION['documentData'], 'default'));

//Таблица с данными по умолчанию.
$html = '<div class="personal-fi-msg">[[!+fi.errorMessage]]</div>
         <div class="personal-fi-msg">[[!+fi.successMessage]]</div>
            <div class="personal__table">
        	  <div class="personal__table-top">
        		<div class="personal__table-title">Данные по умолчанию</div>
        	  </div>
        	  <div class="personal__table-items">
        		<div class="personal__table-item"><strong>Фамилия, Имя, Отчество</strong></div>
        		<div class="personal__table-item"><strong>'
                            .$_SESSION['personalData'][$key]['lastName'].' '
                            .$_SESSION['personalData'][$key]['firstName'].' '
                            .$_SESSION['personalData'][$key]['middleName'].
                        '</strong></div>
        	  </div>
        	  <div class="personal__table-items">
        		<div class="personal__table-item"><strong>Дата рождения</strong></div>
        		<div class="personal__table-item">'.date("d.m.Y", strtotime($_SESSION['personalData'][$key]['birthDate'])).'</div>
        	  </div>
        	  <div class="personal__table-items">
        		<div class="personal__table-item"><strong>Серия паспорта</strong></div>
        		<div class="personal__table-item">'.$_SESSION['documentData'][$keyDoc]['seria'].'</div>
        	  </div>
        	  <div class="personal__table-items">
        		<div class="personal__table-item"><strong>Номер паспорта</strong></div>
        		<div class="personal__table-item">'.$_SESSION['documentData'][$keyDoc]['number'].'</div>
        	  </div>
        	  <div class="personal__table-items">
        		<div class="personal__table-item"><strong>Дата выдачи паспорта</strong></div>
        		<div class="personal__table-item">'.date("d.m.Y", strtotime($_SESSION['documentData'][$keyDoc]['date'])).'</div>
        	  </div>
        	</div>';

$html .='<div class="personal__history">
    	  <div class="personal__history-top">
    		<div class="personal__history-title">Все данные:</div>
    	  </div>
    	  <div class="personal__history-subtitle">Выберите актуальные персональные данные, если они отличаются от установленных по умолчанию</div>
    	  <form class="personal__history-form form" method="post" action="[[~[[*id]]]]">
        		<div class="form__input" style="width:100%">
        		  <label>Фамилия, Имя и Отчество</label>
        		    <select class="select select-hidden" name="fio">';
        			$index = 0;
                    foreach($_SESSION['personalData'] as $person)
                    {
                        $html .= '<option [[!+fi.fio:is=`'.$person['id'].'`:then=`selected`]]'.($index == $key? ' selected ': '').' value="'.$person['id'].'">'.$person['lastName'].' '.$person['firstName'].' '.$person['middleName'].'</option>';
                        $index += 1;
                    }
    
    $html .=     '</select>
    		  </div>
        		<div class="form__input" style="width:100%">
        		  <label>Документ</label>
        		  <select class="select select-hidden" name="document">';
        		  
                    $index = 0;
                    foreach($_SESSION['documentData'] as $document)
                    {
                        $html .= '<option [[!+fi.document:is=`'.$document['id'].'`:then=`selected`]]'.($index == $keyDoc? ' selected ': '').' value="'.$document['id'].'">'.$document['seria'].' '.$document['number'].', выдан '.date("d.m.Y", strtotime($document['date'])).'</option>';
                        $index += 1;
                    }
                
        $html .= '</select>
            </div>
        <button class="form__submit btn btn--green" type="submit" onclick="loading(this)">Сохранить изменения</button>
    </form>
</div>';

return $html;

/*

//onClick="if (document.getElementById('person').style.display=='none') {document.getElementById('person').style='height: auto; bottom: auto; top: 50px;';document.getElementById('fio-styler').className='jq-selectbox jqselect changed focused dropdown opened';document.getElementById('select-text').innerText = '1112';} else {document.getElementById('person').style='height: auto; bottom: auto; top: 50px; display:none';document.getElementById('fio-styler').className='jq-selectbox jqselect changed focused';document.getElementById('select-text').innerText = document.getElementById('sel').innerText || document.getElementById('sel').textContent;}"


if ($all == 1) 
{
    if ($li==1)
        foreach($_SESSION['personalData'] as $person)
            $result=$result.'<li class="sel selected" id="sel" style="">'.$person['lastName'].' '.$person['lastName'].' '.$person['middleName'].'</li>';
    else
        foreach($_SESSION['personalData'] as $person)
            $result=$result.'<option data-v-35e240fe="" value="'.$person['id'].'">'.$person['lastName'].' '.$person['lastName'].' '.$person['middleName'].'</option>';
    return $result;
}

else
    if (!is_null($_SESSION['personalData'][$key][$item]))
        return $_SESSION['personalData'][$key][$item];
    else return '';
*/