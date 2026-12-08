<?php
if (!is_null($_SESSION['manage']['name']))
    return '<a data-v-1da739d1="" href="/settings" class="h4" id="user_name">'.$_SESSION['manage']['name'].'</a>';
else return "";