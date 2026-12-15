// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
// Türkçe sayı biçimi için düzeltme: jQuery Validation varsayılan olarak
// sadece "500.00" (nokta) kabul eder. Türkiye'de ondalık ayırıcı virgüldür
// ("500,00"), bu yüzden "number" ve "range" kurallarını virgülü de kabul
// edecek şekilde değiştiriyoruz (Fiyat, Ağırlık gibi ondalık alanlar için).
// $(function(){...}): sayfa tamamen yüklenince çalışır; o zaman jQuery
// Validation de yüklenmiş olur.
$(function () {
    if (!$.validator) return;
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[\.,]\d+)?$/.test(value);
    };
    $.validator.methods.range = function (value, element, param) {
        var sayi = parseFloat(String(value).replace(',', '.'));
        return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
    };
});