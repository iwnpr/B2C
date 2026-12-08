<?php
/** 
* Перед использованием установить переменные: emailsender, site_name
* Опции:
* [$html] отправить в виде html, если не задан, останется текст
* $address строка адресов через ","
* $subject
* [$subject_prefix] префикс для сообщения напр, "[site_name] Вам письмо"
* $message
* [$filepath] прикрепить файл, если указан
* [$filename] имя файла, если указан $filepath
* [$return] вовзращать результат работы сниппета
*/

$return = true;
$formValues = $hook->getValues();

if($formValues['theme'] == '4')
    return $return;

$formValues = $hook->getValues();
$template = $modx->getChunk($formValues['emailTpl']);
$emailsender = $formValues['emailFrom'];
$address = $_POST['emailaddr'];
$subject = $formValues['emailSubject'];
$address = $formValues['emailTo'];

if (empty($subject)) {
    $subject = '[Без темы]';
}

if (empty($message)) {
    $message = $template;
}

/*Активируем почтовый сервис MODX*/
$modx->getService('mail', 'mail.modPHPMailer');
$modx->mail->set(modMail::MAIL_FROM, $modx->getOption('emailsender'));
$modx->mail->set(modMail::MAIL_FROM_NAME, $modx->getOption('site_name'));
$modx->mail->mailer->SMTPAutoTLS = false;

/*Адрес получателя нашего письма*/
$address = explode(',', $address);
if (is_array($address)) {
    foreach($address as $_) {
        $modx->mail->address('to', trim($_));
    }
}

/*Заголовок сообщения*/
$modx->mail->set(modMail::MAIL_SUBJECT, $subject);
/*Подставляем чанк с телом письма (предварительно его нужно создать)*/
$modx->mail->set(modMail::MAIL_BODY, $message);//$modx->getChunk('myEmailTemplate'));

$html = true;

/*Отправляем*/
if (!empty($html)) 
{
    $modx->mail->setHTML(true);
}

// Отправка файла
// с формы:
// <input id="upfile" type="file" name="photo" value="[[!+fi.photo]]" />
// в сниппете
// $file = $_FILES['file']['tmp_name']; // путь к файлу
// $name = $_FILES['file']['name']; // имя файла

// прикрепляем файл
// if ($filepath) {
//     if (!is_file($filepath)) 
//     {
//         $modx->log(modX::LOG_LEVEL_ERROR, sprintf('sendMail: Файл %s не найден', $filepath));
//     }
//     else 
//     {
//         if (empty($filename)) 
//         {
//             $filename = 'noname-file';
//         }
//         $modx->mail->attach($filepath, $filename);
//     }
// }

if (!$modx->mail->send()) 
{
    $hook->addError('upload','Ошибка отправки');
    
    var_dump($modx->mail->mailer->ErrorInfo);
    $modx->log(modX::LOG_LEVEL_ERROR,'An error occurred while trying to send the email: '.$modx->mail->mailer->ErrorInfo);
    
    if ($return) 
    {
        $hook->addError('upload','Ошибка отправки');
        return false;
    }
}

$modx->mail->reset();
if ($return) 
{
    $modx->setPlaceholder('fi.success','Заявление принято');
    return true;
}