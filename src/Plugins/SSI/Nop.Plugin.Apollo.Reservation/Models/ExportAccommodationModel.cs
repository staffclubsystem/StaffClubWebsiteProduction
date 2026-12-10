namespace Nop.Plugin.Apollo.Reservation.Models;

public partial class ExportAccommodationModel  
{
    public ExportAccommodationModel()
    {
        ProductName = "";
        RelatedDate = "";
        EndDate = "";
        Status = "";
        ProductCost = "";
        OrderProductVarinatId = "";
        Available = "";
        Remaining = "";
        OrderDescription = "";
        PurchaseNote = "";
        WaitingList = "";
        Color = "";
        SKU = "";
        BookingType = "";
        Update = "False";
    }

    #region Properties

    public int ProductId { get; set; }        
   
    public string ProductName { get; set; }

    public string RelatedDate { get; set; }

    public string EndDate { get; set; }

    public string Status { get; set; }

    public string ProductCost { get; set; }

    public string OrderProductVarinatId { get; set; }

    public string Available { get; set; }

    public string Remaining { get; set; }

    public string OrderDescription { get; set; }

    public string PurchaseNote { get; set; }

    public string WaitingList { get; set; }

    public string Color { get; set; }

    public string SKU { get; set; }

    public string BookingType { get; set; }

    public string Update { get; set; }

    #endregion
}
