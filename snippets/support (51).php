<?php
$html = '';
$url ='Support/Issues';

$response = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET'
        ));

if (empty($response['value'])) return '';

$response = $response['value'];
array_multisort(array_column($response, 'created'), SORT_DESC, $response);

foreach($response as $issue)
{
    $url ='Support/Issues('.$issue['id'].')'; 
    
    $answer = $modx->runSnippet('send-request',array(
        'url_path' => $url,
        'json' => true,
        'method' => 'GET'
        ));
        
    $html .= '<div class="contact-us__history-item history"><div class="history__top">';
                    
    if($issue['subject'] === 'Отправить заявление на изменение КИ'){
        $html .= '<div class="history__title">Файл</div>';
        $html .= '<div class="history__date">'.date("d.m.Y", strtotime($issue['created'])).' '.date("H:i:s", strtotime($issue['created'])).'</div>
        </div>
        <div class="history__question">'.$answer['question'].'</div>';
    }
    else{
        $html .= '<div class="history__title">Ваш вопрос</div>
                    <div class="history__subject">'.$issue['subject'].'</div>';
         
         switch ($issue['status']) {
            case 'Новая':
                $html .= '<div class="history__subject support__status support__status_error">Заявка открыта</div>';
                break;
            case 'Открыта':
                $html .= '<div class="history__subject support__status support__status_error">Заявка открыта</div>';
                break;
            case 'В работе':
                $html .= '<div class="history__subject support__status support__status_waiting">Заявка в обработке</div>';
                break;
            case 'Закрыта':
                $html .= '<div class="history__subject support__status support__status_ok">Заявка закрыта</div>';
                break;
        }
        
        $html .= '<div class="history__date">ID: '.$issue['id'].'</div><div class="history__date">'.date("d.m.Y", strtotime($issue['created'])).' '.date("H:i:s", strtotime($issue['created'])).'</div>
                    </div>
                <div class="history__question">'.$answer['question'].'</div>';
    }
    
    if ($answer['answer']!='')
      $html .= '<div class="history__answer">
                  <div class="history__answer-left">
                    <div class="history__answer-logo"> 
                      <img class="ico ico-mono-emblem" style="max-width:none" src="/templates/img/logos/logo_circle.svg">
                    </div>
                  </div>
                  <div class="history__answer-right">
                    <div class="history__date">'.date("d.m.Y H:i:s", strtotime($issue['created'])).'</div>
                    <div class="history__answer-title">Ответ кредитного бюро «КредитИнфо»</div>
                    <div class="history__answer-text">'.$answer['answer'].'</div>
                  </div>
                </div>';
    $html .= '</div>';
}      
    
return $html;