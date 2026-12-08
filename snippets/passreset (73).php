<?php
$error='';

$result = '<!DOCTYPE html>
            <html lang="ru">
              <head>
                <meta charset="utf-8">
                <meta http-equiv="X-UA-Compatible" content="IE=Edge">
                <meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1">
                <meta name="format-detection" content="telephone=no">
                <title>Восстановление пароля</title>
                <link rel="stylesheet" href="/templates/css/imports/bootstrap.min.css">
                <link rel="stylesheet" href="/templates/css/imports/global.min.css">
                <link rel="stylesheet" href="/templates/css/imports/swiper-bundle.min.css">
                <link rel="stylesheet" href="/templates/css/imports/animate.min.css">
                <link rel="stylesheet" href="/templates/css/mainLogin.min.css">
                <link rel="icon" sizes="16x16" href="/templates/img/favicons/favicon-16x16.png" type="image/png">
                <link rel="icon" sizes="32x32" href="/templates/img/favicons/favicon-32x32.png" type="image/png">
              </head>
              <link rel="stylesheet" href="/templates/css/login.min.css">
              <body>
               [[$page-preloader]]
                <div class="all">
                  <!--loginHead-->
                  <div class="loginHead">
                    <div class="loginHead-all">
                      <div class="loginHead-all__logo">
                        <a href="https://bki-ci.ru/">
                          <picture>
                            <source srcset="/templates/img/logos/logo_3.svg" type="image/webp">
                            <img src="/templates/img/logos/logo_3.svg" alt="">
                          </picture>
                        </a>
                      </div>
                    </div>
                  </div>
                  <!--Login-->
                  <div class="login">
                    <div class="container">
                      <div class="login-all" style="align-items: center;">';

if ($username != '')
{    
    $url = 'Account/ForgotPassword';

    $response = $modx->runSnippet('send-post-request',array(
            'url_path' => $url,
            'json' => true,
            'body' => json_encode(['username' => $username]),
            ));
    
    switch ($_SESSION['header'])
    {
        case '404': $error = 'Указанный email или телефон не найден'; break;
        case '403': $error = 'Восстановление невозможно (Аккаунт заблокирован)'; break;
        case '400': $error = 'Bad Request'; break;
        case '405': $error = 'Не верный адрес запроса'; break;
        case '204':
                    $result.= '<div class="login-all__caption" style="display: flex;flex-wrap: wrap;align-content: center;align-items: center;">
                              <img src="/templates/img/login-icon.svg" alt="" style="margin-right: 15px;">
                              <span style="font-size: 26px; margin-left:unset;">Восстановление пароля</span>
                            </div>
                            <div class="login-all__form">
                                <p>
                                    На указанный Вами e-mail/номер телефона был направлен новый пароль.<br><br> В целях безопасности Вашего аккаунта рекомендуем сменить его в настройках личного кабинета.<br><br> С уважением, КредитИнфо.
                                </p>
                            </div>
                            <div class="form-buttons-back">
                                <a href="/">Назад</a>
                            </div>
                          </div>
                        </div>
                      </div>
                    </div>
                    </body>
                        <script src="/templates/js/main.min.js"></script>
                        <script src="/templates/js/jquery-3.6.0.min.js"></script>
                        <script src="/templates/js/jquery.maskedinput.min.js"></script>
                        <script src="/templates/js/main.min.js"></script>
                        <script src="/templates/js/preloader.js"></script>
                    </html>';
                    return $result;
    }
}

$result .= '<div class="login-all__caption" style="display: flex;flex-wrap: wrap;align-content: center;align-items: center;">
              <img src="/templates/img/login-icon.svg" alt="" style="margin-right: 15px;">
              <span style="font-size: 26px; margin-left:unset;">Восстановление пароля</span>
                </div>
                <div class="login-all__form">
            <form method="post" action="[[~[[*id]]]]">
            <label for="username">
              <div class="label-title">Ваш логин:</div>
               <div class="label-subtitle">Номер телефона без 8 или e-mail</div>
            </label>
            <p class="error-label" style="transform: translate(0, -30px);"></p>
            <input id="username" name="username" aria-required="true" aria-invalid="true" required>
            <div class="form-buttons" style="justify-content: space-between;flex-wrap: nowrap;">
              <div class="form-buttons__reg">
                <a href="/">Назад</a>
              </div>
              <div class="form-buttons__log">
                <input type="submit" value="Восстановить">
              </div>
            </div>
            <div class="inline-error">'.$error.'</div>
          </form>
          </div>
      </div>
    </div>
  </div>
</div>
</body>
<script src="/templates/js/jquery-3.6.0.min.js"></script>
<script src="/templates/js/jquery.maskedinput.min.js"></script>
<script src="/templates/js/main.min.js"></script>
<script src="/templates/js/preloader.js"></script>
</html>';

return  $result;