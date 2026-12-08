<?php
switch ($_SESSION['manage']['trafficLight'])
{
    case 'R':
        $empty = '<li data-v-e7511ce8="" class="status-list__item">Нет данных</li>';
        $ok = '<li data-v-e7511ce8="" class="status-list__item status-list__item_ok">Нет просрочек</li>';
        $warning = '<li data-v-e7511ce8="" class="status-list__item status-list__item_warning">Были просрочки менее 60 дней</li>';
        $error = '<li data-v-e7511ce8="" class="status-list__item status-list__item_error status-list__item_active">Есть не закрытые просрочки или были свыше 60 дней</li> ';
        break;
    case 'Y':
        $empty = '<li data-v-e7511ce8="" class="status-list__item">Нет данных</li>';
        $ok = '<li data-v-e7511ce8="" class="status-list__item status-list__item_ok">Нет просрочек</li>';
        $warning = '<li data-v-e7511ce8="" class=\"status-list__item status-list__item_warning status-list__item_active">Были просрочки менее 60 дней</li>';
        $error = '<li data-v-e7511ce8="" class=\"status-list__item status-list__item_error">Есть не закрытые просрочки или были свыше 60 дней</li> ';
        break;
    case 'G':
        $empty = '<li data-v-e7511ce8="" class="status-list__item">Нет данных</li>';
        $ok = '<li data-v-e7511ce8="" class="status-list__item status-list__item_ok status-list__item_active">Нет просрочек</li>';
        $warning = '<li data-v-e7511ce8="" class="status-list__item status-list__item_warning">Были просрочки менее 60 дней</li>';
        $error = '<li data-v-e7511ce8="" class="status-list__item status-list__item_error">Есть не закрытые просрочки или были свыше 60 дней</li> ';
        break;
    case 'none':
        $empty = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_active status-list__item_active\">Нет данных</li>';
        $ok = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_ok\">Нет просрочек</li>';
        $warning = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_warning\">Были просрочки менее 60 дней</li>';
        $error = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_error\">Есть не закрытые просрочки или были свыше 60 дней</li> ';
        break;
    case 'request-only':
        $empty = '<li data-v-e7511ce8=\"\" class=\"status-list__item\ status-list__item_active">Нет данных</li>';
        $ok = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_ok\">Нет просрочек</li>';
        $warning = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_warning\">Были просрочки менее 60 дней</li>';
        $error = '<li data-v-e7511ce8=\"\" class=\"status-list__item status-list__item_error\">Есть не закрытые просрочки или были свыше 60 дней</li> ';
        
}

if (!$_SESSION['manage']['identified'])
{
    $empty = '<li data-v-e7511ce8="" class="status-list__item status-list__item_active">Нет данных</li>';
    $ok = '<li data-v-e7511ce8="" class="status-list__item status-list__item_ok">Нет просрочек</li>';
    $warning = '<li data-v-e7511ce8="" class="status-list__item status-list__item_warning">Были просрочки менее 60 дней</li>';
    $error = '<li data-v-e7511ce8="" class="status-list__item status-list__item_error">Есть не закрытые просрочки или были свыше 60 дней</li> ';
}

return '<div data-v-e7511ce8="" class="current-status">
		    <h3 data-v-e7511ce8="">Ваш статус</h3> 
		    <ul data-v-e7511ce8="" class="status-list">'
		        .$empty.$ok.$error.$warning.
		    '</ul>
        </div>';