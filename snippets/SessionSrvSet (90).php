<?php
$srvs[0]['id'] = 47;
$srvs[0]['serviceName'] = 'Индивидуальный рейтинг';
$srvs[0]['description'] = 'Индивидуальный рейтинг позволяет оценить вашу кредитоспособность. На его основе кредитные организации принимают решение об одобрении заявки на кредит. Кроме того, все чаще, индивидуальный рейтинг применяется для проверки благонадежности соискателей при приеме на работу, продаже и сдаче недвижимости в аренду.';
$srvs[0]['pageIcon'] = 'ico-mono-scoring';
$srvs[0]['pageLink'] = '/credit-score';
$srvs[0]['btnText'] = 'Заказать';
$srvs[0]['btnLink'] = '/payment/credit-scoring'; 

$srvs[1]['id'] = 11;
$srvs[1]['serviceName'] = 'Кредитный отчет';
$srvs[1]['description'] = 'Кредитный отчет - это информация о вашей кредитной истории, оформленная в виде документа, разделы и содержание которого определены федеральным законом. В отчете содержатся сведения о принятых на себя обязательствах по договорам займа и кредитной дисциплине заемщика.';
$srvs[1]['pageIcon'] = 'ico-mono-report';
$srvs[1]['pageLink'] = '/credit-report';
$srvs[1]['btnText'] = 'Получить';
$srvs[1]['btnLink'] = '/payment/credit-report';

$srvs[2]['id'] = 34;
$srvs[2]['serviceName'] = 'Сводный отчёт бюро';
$srvs[2]['description'] = 'Сводный кредитный отчет- это возможность получить информацию о своей кредитной истории из 2-х крупнейших БКИ в России в одном документе.';
$srvs[2]['pageIcon'] = 'ico-mono-report-consolidated';
$srvs[2]['pageLink'] = '/credit-score';
$srvs[2]['btnText'] = 'Обновить данные';
$srvs[2]['btnLink'] = '/services/combined-report';

$srvs[3]['id'] = 1;
$srvs[3]['serviceName'] = 'Запрос в ЦККИ';
$srvs[3]['description'] = 'Получите список бюро кредитных историй, в которых хранится информация о Вашей кредитной истории. Также услуга позволяет изменить или аннулировать код субъекта кредитной истории.';
$srvs[3]['pageIcon'] = 'ico-mono-ckki';
$srvs[3]['pageLink'] = '/ccch-request';
$srvs[3]['btnText'] = 'Выполнить';
$srvs[3]['btnLink'] = '/payment/ccch-request';

$srvs[4]['id'] = 21;
$srvs[4]['serviceName'] = 'Подписка на кредитный отчет';
$srvs[4]['description'] = 'Сервис Бюро, который позволяет физическим лицам в течение года запрашивать неограниченное количество раз актуальную информацию о своей кредитной истории.';
$srvs[4]['pageIcon'] = 'ico-mono-report-subscription';
$srvs[4]['pageLink'] = '/payment/credit-report/subscription';
$srvs[4]['btnText'] = 'Подключить';
$srvs[4]['btnLink'] = '/payment/credit-report/subscription';

$srvs[5]['id'] = 16;
$srvs[5]['serviceName'] = 'Сервис оповещений';
$srvs[5]['description'] = 'Получайте уведомления об изменениях в Вашей кредитной истории. Услуга поможет защититься от кредитного мошенничества, уведомив об оформлении нового кредита.';
$srvs[5]['pageIcon'] = 'ico-mono-alerts';
$srvs[5]['pageLink'] = '/notifications';
$srvs[5]['btnText'] = 'Подключить';
$srvs[5]['btnLink'] = '/payment/notifications';

$_SESSION['srvs'] = $srvs;