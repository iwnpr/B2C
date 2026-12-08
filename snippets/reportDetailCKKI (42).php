<?php
$url ='https://b2c.rs-cb.ru/v1/Service(1)/Reports('.$guid.')/Format(1)/$value?api-version=1.0';

$options = array(
    'http' => array(
        'header'  => "Content-type: application/json-patch+json\r\n"."Authorization: Bearer ".$_SESSION['token']."\r\n",
        'method'  => 'GET',
        'ignore_errors' => true
    ),
    "ssl" => array(
        "verify_peer" => false,
        "verify_peer_name" => false,
    )
);

try
{
    
    $context  = stream_context_create($options);
    $xmlString = file_get_contents($url, false, $context);
}
catch (Exception $error)
{
    //$response = $error['message'];
}


$html = '';

if ($xmlString)
    {
        $xml = new \SimpleXMLElement($xmlString);

        $bkiList = '';

        if (count($xml->TBODY->ResData->BKIList->BKI) > 0)
            {
                $bkiList .= '<ol class="company-list">';

                foreach ($xml->TBODY->ResData->BKIList->BKI as $bkiItem)
                {
                    $bkiList .= '
                        <li>
                            <div class="company-list__logo">
                                <img src="templates/img/content/logo2.png" alt="">
                            </div>
                            <div class="company-list__info">
                                <strong class="second-font large-font">'.$bkiItem->BKIName.'</strong> 
                                Номер БКИ в государственном реестре: '.$bkiItem->BKINumber.'<br>'.$bkiItem->BKIAddress.'
                            </div>
                        </li>
                    ';
                }

                $bkiList .= '</ol>';
            }

        $html .= '
            <section class="vertical-section">
        
                <h2>Результаты запроса в Центральный каталог кредитных историй</h2>
            
                <p>На запрос информации о бюро кредитных историй, в которых хранится кредитная история субъекта, по следующим реквизитам:</p>
                
                <div class="user-info">
                    <strong class="second-font large-font">'.$xml->TBODY->KeyData->KEYNP->LastName.' '.$xml->TBODY->KeyData->KEYNP->FirstName.' '.$xml->TBODY->KeyData->KEYNP->MiddleName.'</strong>
                    <br>
                    Паспорт '.$xml->TBODY->KeyData->KEYNP->DocNumber.' выдан '.$xml->TBODY->KeyData->KEYNP->DocDelivDate.'
                </div>
                
            </section>
                
            <section class="vertical-section">
                <h2>Автоматизированная система ЦККИ сообщила следующее:</h2>
            
                <p>Дата формирования ответа АС ЦККИ: '.$xml->THEADER->CreateDate.'.</p>
                    
                <p>'.$xml->TBODY->ResData->ResText.'</p>
            
                '.$bkiList.'
            
            </section>';
    }

return $html;





/*
https://b2c.rs-cb.ru/v1/Service(1)/Reports(cb5525b7-8e2f-418d-bdca-8cbeac79439e)/Format(1)/$value?api-version=1.0

<REPLY service="ccch-request" version="1">
  <extended request-datetime="23.09.2020 20:19:32" request-status="1" response-id="393427">
    <result code="900" request-type="InquiryBKI" response-date="28.09.2020" />
    <data text="Соответствующая кредитная история сформирована в следующем (следующих) БКИ:" />
    <data-ext text="АО &quot;Национальное бюро кредитных историй&quot;" />
    <data-ext text="Акционерное общество &quot;Объединенное Кредитное Бюро&quot;" />
    <data-ext text="ООО &quot;Эквифакс Кредит Сервисиз&quot;" />
  </extended>
  <THEADER>
    <CreateDate>28.09.2020</CreateDate>
  </THEADER>
  <TBODY>
    <KeyData>
      <KEYNP>
        <LastName>Филиппова</LastName>
        <FirstName>Ирина</FirstName>
        <MiddleName>Размиковна</MiddleName>
        <DocNumber>6000284684</DocNumber>
        <DocDelivDate>10.10.2000</DocDelivDate>
      </KEYNP>
    </KeyData>
    <ResData>
      <ResCode>900</ResCode>
      <ResText>Соответствующая кредитная история сформирована в следующем (следующих) БКИ:</ResText>
      <BKIList>
        <BKI>
          <BKIName>АО "Национальное бюро кредитных историй"</BKIName>
          <BKINumber>077-00003</BKINumber>
          <BKIAddress>121069,  г. Москва, Скатертный переулок, д.20, стр. 1 (495) 221-78-37, факс доб. 125</BKIAddress>
          <BKISign>0</BKISign>
        </BKI>
        <BKI>
          <BKIName>Акционерное общество "Объединенное Кредитное Бюро"</BKIName>
          <BKINumber>077-00009</BKINumber>
          <BKIAddress>115184, г.Москва, ул. Большая Татарская, д.9,  этаж 4, помещение 51 (495) 665-51-73</BKIAddress>
          <BKISign>0</BKISign>
        </BKI>
        <BKI>
          <BKIName>ООО "Эквифакс Кредит Сервисиз"</BKIName>
          <BKINumber>078-00012</BKINumber>
          <BKIAddress>129090, г.Москва, ул. Каланчевская, д.16, стр.1 (495) 967-30-91/(495) 790-73-31</BKIAddress>
          <BKISign>0</BKISign>
        </BKI>
      </BKIList>
      <ResFullText>В ответ на Ваш запрос:
   дата запроса: 28.09.2020
   фамилия: Филиппова
   документ: 6000284684

Центральный каталог кредитных историй сообщает:
По состоянию на 28.09.2020
Соответствующая кредитная история сформирована в следующем (следующих) БКИ:

Номер БКИ из государственного реестра бюро кредитных историй: 077-00003  
Наименование организации: АО "Национальное бюро кредитных историй" 
Адрес (место нахождения) и телефон: 121069,  г. Москва, Скатертный переулок, д.20, стр. 1 (495) 221-78-37, факс доб. 125 
 
Номер БКИ из государственного реестра бюро кредитных историй: 077-00009  
Наименование организации: Акционерное общество "Объединенное Кредитное Бюро" 
Адрес (место нахождения) и телефон: 115184, г.Москва, ул. Большая Татарская, д.9,  этаж 4, помещение 51 (495) 665-51-73 
 
Номер БКИ из государственного реестра бюро кредитных историй: 078-00012  
Наименование организации: ООО "Эквифакс Кредит Сервисиз" 
Адрес (место нахождения) и телефон: 129090, г.Москва, ул. Каланчевская, д.16, стр.1 (495) 967-30-91/(495) 790-73-31 
 
</ResFullText>
    </ResData>
  </TBODY>
</REPLY>
*/