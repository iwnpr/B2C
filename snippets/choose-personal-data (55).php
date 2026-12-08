<?php
$person = $hook->getValue('fio');
$document = $hook->getValue('document');

$url ='Manage/RequestNameData/Choose('.$person.')';

$response = $modx->runSnippet('send-request',array(
    'url_path' => $url,
    'json' => true,
    'method' => 'PUT'
    ));

$url ='Manage/RequestDocumentData/Choose('.$document.')';

$response = $modx->runSnippet('send-request',array(
    'url_path' => $url,
    'json' => true,
    'method' => 'PUT'
    ));

if ($_SESSION['header'] == '204')
{
  /* ЗАПРОС СПИСКА СЕРВИСОВ */ 
  $modx->setPlaceholder('fi.successMessage','<span class="success">Данные успешно сохранены!</span>');
  $modx->runSnippet('UpdSessionSrv'); 
  return true;
}
else
{
  $modx->setPlaceholder('fi.errorMessage','<span class="error">При попытке изменить личные данные произошла ошибка!</span>'); 
  return true;
}