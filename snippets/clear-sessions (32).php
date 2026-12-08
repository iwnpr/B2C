<?php
if(isset($_SESSION['token']))
    unset($_SESSION['token']);

if(isset($_SESSION['accessToken']))
    unset($_SESSION['accessToken']);

if(isset($_SESSION['manage']))
    unset($_SESSION['manage']);    

if(isset($_SESSION['services']))
    unset($_SESSION['services']);

if(isset($_SESSION['documentData']))
    unset($_SESSION['documentData']);
    
if(isset($_SESSION['personalData']))
    unset($_SESSION['personalData']);