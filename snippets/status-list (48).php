<?php
if (!$_SESSION['manage']['identified'])
{
    return '<div class="section__status">
      <div class="section__status-top">
        <div class="section__status-title">Пройдите идентификацию для доступа ко всем услугам.</div>
      </div>
      <div class="section__status-bottom">
        <a class="section__get-btn btn btn-red" href="/account/identification" style="z-index: 10;">Идентификация</a>
      </div>
    </div>';
}