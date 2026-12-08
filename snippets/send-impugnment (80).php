<?php
$uploaddir = 'templates/document/application/';

// разрешённые расширения файлов
$allowedExt = array('pdf', 'zip', 'rar');

// максимальный размер файла (512 Кбайт)
$maxFileSize = 1024*1024;

// имя файла
$fileName = basename($_FILES['upload']['name']);

// размер
$fileSize = filesize($_FILES['upload']['tmp_name'] );

// расширение файла
$fileExt = mb_strtolower(pathinfo($fileName, PATHINFO_EXTENSION));
$uploadfile = $uploaddir . date('d.m.Y_H:i') . '_' . $_SESSION['manage']['id'] . '_' . $_SESSION['manage']['name'] . '.' . $fileExt;

$i = 0;

if(isset($_FILES['upload']['name'])) 
{
    $total_files = count($_FILES['upload']['name']);
    for($key = 0; $key < $total_files; $key++) 
    {
          
        $i++;
        // имя файла
        $fileName = basename($_FILES['upload']['name'][$key]);
        
        // размер
        $fileSize = filesize($_FILES['upload']['tmp_name'][$key]);
        
        // расширение файла
        $fileExt = mb_strtolower(pathinfo($fileName, PATHINFO_EXTENSION));
        
        $uploadfile = $uploaddir . date('d.m.Y_H:i') . '_' . $_SESSION['manage']['id'] . '_' . $_SESSION['manage']['name'] . '_' . $i . '.' .$fileExt;
        
        // если имя файла не пустое
        if ($fileName != '') 
        {
          if(!in_array($fileExt, $allowedExt)) 
          {
            // файл имеет недопустимый тип
            $errorMsg = 'Файл ' . $fileName . ' имеет не разрешённый тип.';
            return 
                '<div data-v-23b43ec0="" class="success">
                    <h1 data-v-23b43ec0="" class="enter-page__title enter-page__title_small">
                        Ошибка! Не удалось загрузить файл. ' . $errorMsg . '
                    </h1>
                </div>';
          }
        
        if($fileSize > $maxFileSize) 
        {
            // файл имеет размер больше максимального
            $errorMsg = 'Размер файла '. $fileName .' - '.$fileSize.' превышает '.($maxFileSize/1024).' Кбайт.';
            return 
                '<div data-v-23b43ec0="" class="success">
                    <h1 data-v-23b43ec0="" class="enter-page__title enter-page__title_small">
                        Ошибка! Не удалось загрузить файл. ' . $errorMsg . '
                    </h1>
                </div>';
          }
          
        }
       
    if (move_uploaded_file($_FILES['upload']['tmp_name'][$key], $uploadfile)) {
         
        } 
    else {
            return 
                '<div data-v-23b43ec0="" class="success">
                    <h1 data-v-23b43ec0="" class="enter-page__title enter-page__title_small">
                        Ошибка! Не удалось загрузить файл ' . $_FILES['upload']['tmp_name'][$key] . '
                    </h1>
                </div>';
        }   
    }

}

else return 
        '<div data-v-23b43ec0="" class="success">
            <h1 data-v-23b43ec0="" class="enter-page__title enter-page__title_small">
                Не удалось загрузить файл! 
            </h1>
        </div>';

return '<div data-v-23b43ec0="" class="success">
            <h1 data-v-23b43ec0="" class="enter-page__title enter-page__title_small">
                <span data-v-23b43ec0="" class="enter-page__title-ico">&#xe917;</span>
                Ваше заявление успешно отправлено в бюро. Обработка заявления занимает до 30 дней.
                После завершения работ по заявлению Вам будет направлен официальный ответ.
            </h1>
        </div>';