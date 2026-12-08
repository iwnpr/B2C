<?php
if($_SESSION['manage']['identified'])
    return '<form class="contact-us__form form" enctype="multipart/form-data" method="post">
                <div class="form__title">Задать свой вопрос [[!+fi.error.issue]]</div>
                <div class="form__input">
                    <label>Тема вопроса</label>
                    <div class="select">
                        <select required name="theme" class="select select-hidden" id="selection"> 
                            <option value="1" [[!+fi.theme:is=`1`:then=`selected`]]>Вопрос по кредитному рейтингу</option> 
                            <option value="2" [[!+fi.theme:is=`2`:then=`selected`]]>Вопрос по кредитному отчету</option> 
                            <option value="3" [[!+fi.theme:is=`3`:then=`selected`]]>Несоответствие данных кредитного отчета</option> 
                            <option value="4" [[!+fi.theme:is=`4`:then=`selected`]]>Отправить заявление на изменение КИ</option>
                            <option value="5" [[!+fi.theme:is=`6`:then=`selected`]]>Другой вопрос</option>
                        </select>
                    </div>
                </div>
                <div class="form__input">
                    <label for="txtArea" id="txtArea-label">Ваш вопрос</label>
                    <textarea placeholder="Введите текст вопроса" name="message" id="txtArea" value=""></textarea>
                    <label for="upload" id="upload-label" style="display: none;">Выберите файл в формате zip или pdf:</label>
                    <input type="file" name="file" id="upload" accept=".zip,.pdf" style="display: none;">
                </div>
                <p class="form-alert">[[+fi.error.upload]]</p>
                <button class="form__submit btn btn--green" type="submit" onclick="execFeedback()">Отправить</button>
            </form>';
 else
    return '<form class="contact-us__form form" enctype="multipart/form-data" method="post" action="[[~[[*id]]]]">
                <div class="form__title">Задать свой вопрос [[!+fi.error.issue]]</div>
                <div class="form__input">
                    <label>Тема вопроса</label>
                    <div class="select" onchange="">
                        <select required name="theme" class="select select-hidden" name="type">
                            <option value="1" [[!+fi.theme:is=`1`:then=`selected`]]>Техническая ошибка</option> 
                            <option value="2" [[!+fi.theme:is=`2`:then=`selected`]]>Другой вопрос</option>
                        </select>
                    </div>
                </div>
                <div class="form__input">
                    <label for="message">Ваш вопрос</label>
                    <textarea placeholder="Введите текст вопроса" name="message" id="txtArea" value=""></textarea>
                </div>
                <p class="form-alert">[[+fi.error.upload]]</p>
                <button class="form__submit btn btn--green" type="submit" onclick="execFeedback()">Отправить</button>
            </form>';