<?php
$theme[1] = 'Вопрос по кредитному рейтингу';
$theme[2] = 'Вопрос по кредитному отчету';
$theme[3] = 'Несоответствие данных кредитного отчета';
$theme[4] = 'Отправить заявление на изменение КИ';
$theme[5] = 'Другой вопрос';

$formValues = $hook->getValues();
$subject = $formValues['theme'];
$message = $formValues['message'];
    
if($subject === '4')
{
    //Файл существует
    if (empty($formValues['file'])) 
    {
        $hook->addError('upload','Не выбран документ для загрузки');
        return false;
    }
    
    $allowedExt = array('pdf','zip'); // разрешённые расширения файлов
    $maxFileSize = 15 * 1024 * 1024; // максимальный размер файла (байт)
    $fileName = htmlspecialchars($_FILES['file']['name'], ENT_QUOTES, 'UTF-8'); // имя файла
    $fileSize = filesize( $formValues['file']['tmp_name'] ); // размер
    $fileExt = mb_strtolower(pathinfo($fileName, PATHINFO_EXTENSION)); // расширение файла
    
    // Файл имеет правильное расширение
    if(!in_array($fileExt, $allowedExt)) 
    {
        $hook->addError('upload', 'Расширение файла ' . $fileName . ' не соответствует разрешенным pdf или zip.');
        return false;
    }
  
    //  Файл нужного размера
    if($fileSize > $maxFileSize) 
    {
        $hook->addError('upload','Размер файла '. $fileName .' превышает 15 мегабайт.');
        return false;
    }
    
    //формаривание имени файла и сохранение файла
    $dateTime = date("d.m.Y-H_i_s");
    $message = $dateTime.'_'.$fileName;
    $fileName = $dateTime.'_поступило_заявление_от_'.$senderName.'.'.$fileExt;
    $senderName = $_SESSION['manage']['name'];
    $fullPath = '/home/admin/web/lk.rs-cb.ru/public_html/docs/'.$dateTime."_поступило_заявление_от_".$senderName.".".$fileExt;
    $BackupPath = '/home/admin/web/lk.rs-cb.ru/public_html/zayv/'.$dateTime."_поступило_заявление_от_".$senderName.".".$fileExt;
    
    //Перемещаем файл из темповой папки в docs
    try
    {
        if (move_uploaded_file($_FILES['file']['tmp_name'], $BackupPath))
        {
            copy($BackupPath, $fullPath);
        }
        else
        {
            $modx->log(MODX_LOG_LEVEL_ERROR, "Не удалось переместить файл");
        }
    }
    catch(Exception $e){
        $modx->log(MODX_LOG_LEVEL_ERROR, $e->getMessage());
    }
    
    // $modx->setPlaceholder('fi.successMessage','Ваше заявление принято');
    // return true;
}
else{
    if($message === null || trim($message) === ''){
        $hook->addError('upload','Для выбранной темы сообщение обязательно к заполнению.');
        return false;
    }
}

// Отправляем сообщение в Hesk
$url ='Support/Issues';
$issue = $theme[$subject];
$response = $modx->runSnippet('send-post-request',array(
        'url_path' => $url,
        'json' => true,
        'body' => json_encode(['subject' => $issue, 'question' => $message])
        ));

switch ($_SESSION['header'])
{
    case '204': $modx->sendRedirect('support/ok');
    case '401': $modx->sendRedirect('/');
    case '400': $modx->sendRedirect('support/error');
}