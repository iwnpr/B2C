<?php
//Начало страницы
$result = '[[$page-preloader]]
                <div class="all">
                  <!--Preloader-->
                  <!--loginHead-->
                  <div class="loginHead">
                    <div class="loginHead-all">
                      <div class="loginHead-all__logo">
                        <a href="https://bki-ci.ru">
                          <picture>
                            <source srcset="templates/img/logos/logo_3.svg" type="image/webp">
                            <img src="templates/img/logos/logo_3.svg" alt="">
                          </picture>
                        </a>
                      </div>
                    </div>
                  </div>
                  <!--Login-->
                  <div class="register">
                      <div class="container">
                        <div class="register-all">';

//Форма регистрации <span>Быстрый доступ в личный кабинет можно получить через <a href="https://online.rsb.ru/">интернет-банк</a> АО «Банк Русский стандарт» </span>
if (!isset($_SESSION['registration']))
{
    $result .= ' <div class="register-all__caption">
                        <img src="/templates/img/login-icon.svg" alt="">
                        <span>Регистрация</span>
                </div>
                <div class="register-all__text" style="display: block;text-align: center;">
                    <span>Для доступа к сервисам личного кабинета после регистрации необходимо пройти процедуру удостоверения личности (идентификация)</span>
                    
                </div>
                <div class="register-all__form">
                    [[$FormIt_RegistrationForm]]
                </div>
              </div>
            </div>
        </div>';
}
else
{
    if(isset($_SESSION['registration']))
        unset($_SESSION['registration']);
    
    $result .=  '<div class="register-all__form">
                    <h1 class="enter-page__title enter-page__title_small" style="text-align: center;">
                        Подтверждение регистрации
                    </h1> 
                    <p style="text-align: center;">
                        На ваш e-mail/телефон, указанный при регистрации, был выслан код.<br>Введите  его в поле ниже.
                    </p>
                    [[$FormIt_RegistrationCode]]
                    <div class="hr"></div>
                    </div>
                </div>
              </div>
            </div>
        </div>';
}


return $result;