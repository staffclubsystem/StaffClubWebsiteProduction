//! gettotalbookingattributecheck.js
//! version : 4.9
//! authors : Select Systems
//! license : MIT
function toFloat(price) {
  var value = price.replace(/(,|\.)([0-9]{3})/g, '$2');
  value = value.replace(/(,|\.)/, '.');
  value = value.replace(/[^0-9.-]+/g, "");
  return parseFloat(value);
}
function getTotalCart() {
  var total = 0;
  var totalbooked = 0;
  var requiredTotal = 0;
  var purchaseLimit = 0;

  $("span.requiredItem").each(function () {
    var id = $(this).attr("id");
    if ($("#AddRequiredBooking" + id).is(':checked')) {
      var priceValue = $(this).find(".price-value-" + id).text();
      var floatValue = toFloat(priceValue);
      requiredTotal += floatValue;
      //alert(requiredTotal);
    }
  });

  $("span.item").each(function () {
    var elementAttributes = document.getElementsByClassName("attribute-options");
    var elementProduct = document.getElementsByClassName("product");
    var id = $(this).attr("id");
    var remaining = parseInt($('#Remaining' + id).text());
    var qty = parseInt($('#BookQty' + id).val());
    if (qty > remaining) {
      qty = remaining;
      $('#BookQty' + id).val(qty);
      $('.remainingError').show();
    }
    else {
      $('.remainingError').hide();
    }

    for (var i = 0; i < elementAttributes.length; i++) {
      elementAttributes[i].style.display = '';
    }
    for (var i = 0; i < elementProduct.length; i++) {
      elementProduct[i].style.display = '';
    }
    if (qty > 1) {
      for (var i = 0; i < elementAttributes.length; i++) {
        elementAttributes[i].style.display = 'none';
      }
      for (var i = 0; i < elementProduct.length; i++) {
        elementProduct[i].style.display = 'none';
      }
    }

    if ($("#AddBooking" + id).is(':checked')) {
      if (qty == 0) {
        qty = 1;
        $('#BookQty' + id).val(qty);
      }
      totalbooked = totalbooked + 1;
      var priceValue = $(this).find(".price-value-" + id).text();
      var floatValue = toFloat(priceValue);
      total = total + parseFloat(floatValue) * qty;
      //alert(total);
      $('#BookQty' + id).prop("disabled", false);
    }
    else {
      qty = 0;
      $('#BookQty' + id).val(qty);
      $('#BookQty' + id).prop("disabled", true);
    }
  });

  total += requiredTotal;

  $.ajax({
    url: '/FormatCurrencyForCurrentStore',
    data: { total: total },
    dataType: "json",
    success: function (data) {
      $("#lbl_total").text(data.TotalBookingPrice);
    }
  });

  $("#lbl_totalBooked").text(totalbooked);
}