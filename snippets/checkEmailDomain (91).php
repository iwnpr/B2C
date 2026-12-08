<?php
// Создайте сниппет с именем checkEmailDomain
$email = $hook->getValue('email');
$allowedDomains = ['рф', 'ru', 'su'];

// Извлекаем домен из введенного email
$domain = substr(strrchr(substr(strrchr($email, "@"), 1), "."), 1);

if (!in_array($domain, $allowedDomains)) {
    $hook->addError('email', 'Регистрация с данного почтового домена запрещена.');
    return false;
}
return true;