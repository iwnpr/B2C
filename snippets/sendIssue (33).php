<?php
/*
{
  "subject": "string",
  "question": "string"
}
*/

$theme[1] = 'Вопрос по кредитному рейтингу';
$theme[2] = 'Вопрос по кредитному рейтингуВопрос по кредитному отчету';
$theme[3] = 'Несоответствие данных кредитного отчета';
$theme[4] = 'Отправить заявление на изменение КИ';
$theme[6] = 'Другой вопрос';

$subject = $hook->getValue('theme');
$message = $hook->getValue('message');

$url ='https://b2c.rs-cb.ru/v1/Support/Issues?api-version=1.0';
$options = array(
    'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'POST',
        'ignore_errors' => true,
        'content' => json_encode(['subject' => $theme[$subject], 'question' => $message])
            ),
    'ssl'=>array(
        'verify_peer' => false,
        'verify_peer_name' => false,
    )
);

try
{
    $response = $modx->runSnippet('sendRequest',array(
        'url_path' => $url,
        'settings' => $options
        ));

}
catch (Exception $ex)
{
    $modx->sendRedirect('support/error');  
}

$modx->sendRedirect('support/ok');

return true;

//$hook->addError('issue','Ошибка! '.$theme);

/*
<div data-v-23b43ec0="" data-v-02d35202="" class="form-wrap form-wrap_logo-bg">
    <div data-v-23b43ec0="" class="success">
        <h1 data-v-23b43ec0="" class="enter-page__title enter-page__title_small">
            <span data-v-23b43ec0="" class="enter-page__title-ico"></span>
            Сообщение успешно отправлено!
        </h1>
    </div>
</div>

*/