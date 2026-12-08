<?php
//проверка наличия токена и редирект в случае отсутствия
//if (!isset($_SESSION['token']))
//    $modx->sendRedirect('#');
if ($_SESSION['manage'] == '') {
    $url = 'Manage';
    $response = $modx->runSnippet('send-request', array('url_path' => $url, 'json' => true, 'method' => 'GET',));
    $_SESSION['manage'] = $response;
}
switch ($_SESSION['manage']['trafficLight']) {
    case 'R':
        $stringStatus = 'Плохая кредитная история';
        $pStatus = 'Плохая кредитная история. Вы имеете текущую задолженность и/или, возможно, имеете историческую задолженность сроком свыше 60 дней.';
        $statusClass = 'header-icon-color-R';
    break;
    case 'Y':
        $stringStatus = 'Хорошая кредитная история';
        $pStatus = 'Хорошая кредитная история. У вас нет текущей задолженности, при этом вы имеете историческую задолженность сроком не более 60 дней.';
        $statusClass = 'header-icon-color-Y';
    break;
    case 'G':
        $stringStatus = 'Отличная кредитная история';
        $pStatus = 'Отличная кредитная история. У вас нет текущей задолженности.';
        $statusClass = 'header-icon-color-G';
    break;
    case 'none':
        $stringStatus = 'Нет информации';
        $pStatus = 'В Бюро не найдена информация о вашем платёжном поведении, имеющихся кредитах и/или запросах из финансовых организаций. Это может означать, что у вас нет кредитов или при получении кредита информация в наше Бюро не передавалась.';
        $statusClass = 'header-icon-color-none';
    break;
    case 'request-only':
        $stringStatus = 'Нет кредитной истории в Бюро, но есть запросы по данному субъекту';
        $pStatus = 'В Бюро не найдена информация о вашем платёжном поведении и/или имеющихся кредитах. Это может означать, что у вас нет кредитов или при получении кредита информация в наше Бюро не передавалась. При этом в Бюро содержится информация о поступивших запросах в отношении вас от финансовых организаций.';
        $statusClass = 'header-icon-color-only';
}
if (!$_SESSION['manage']['identified']) {
    $stringStatus = 'Сервис недоступен';
    $pStatus = 'Сервис для неидентифицированного аккаунта недоступен.';
    $statusClass = 'header-icon-color-none';
}
return '<div class="header__status">
          <div class="header__status-top">
            <div class="header__status-title">Ваш статус:</div>
          </div>
          <div class="header__status-body">
            <div class="header__status-text">' . $stringStatus . '</div>
            <div class="header__status-icon ' . $statusClass . '"></div>
          </div>
          <div class="header__status__popup">' . $pStatus . '</div>
        </div>';