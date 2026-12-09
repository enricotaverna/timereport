using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class persons_lookup_form : System.Web.UI.Page
{

    // recupera oggetto sessione
    public TRSession CurrentSession;

    protected void Page_Load(object sender, EventArgs e)
    {
        Auth.CheckPermission("MASTERDATA", "PERSONE");

        // recupera oggetto con variabili di sessione
        CurrentSession = (TRSession)Session["CurrentSession"];
        FVMode.Value = FVPersone.CurrentMode.ToString();

        if (!IsPostBack)
        {
            if (Request.QueryString["Persons_Id"] != null)
            {
                FVPersone.ChangeMode(FormViewMode.Edit);
                FVPersone.DefaultMode = FormViewMode.Edit;
            }

            // In Insert mode il FormView non fa DataBound (non c'è record da caricare),
            // quindi la DDL deve essere popolata qui. In Edit mode ci pensa FVPersone_DataBound
            // dopo che FVPersone.DataItem è disponibile (altrimenti SelectedValue va perso).
            PopulateDDLEmployeeNumber();
        }
    }

    // In Edit mode scatta dopo che il FormView ha caricato il record dal DB,
    // così FVPersone.DataItem è disponibile e SelectedValue viene impostato
    // correttamente nel ViewState. Senza questo, al postback di Update il valore
    // si perde perché il controllo è disabled e il browser non lo invia.
    protected void FVPersone_DataBound(object sender, EventArgs e)
    {
        PopulateDDLEmployeeNumber();
    }

    private void PopulateDDLEmployeeNumber()
    {
        DropDownList ddlEmployeeNumber = (DropDownList)FVPersone.FindControl("DDLEmployeeNumber");
        if (ddlEmployeeNumber == null) return;

        // Ricostruisce la lista da zero (il metodo può essere richiamato ad ogni DataBound)
        ddlEmployeeNumber.Items.Clear();
        ddlEmployeeNumber.Items.Add(new ListItem("Non rilevante", ""));

        foreach (DataRow drRow in CurrentSession.dtPersonale.Rows)
        {
            ListItem liItem = new ListItem(drRow["EmployeeNumber"].ToString() + " " + drRow["Consulente"].ToString(), drRow["EmployeeNumber"].ToString());
            ddlEmployeeNumber.Items.Add(liItem);
        }

        // Set the default value if in edit mode
        if (FVPersone.CurrentMode == FormViewMode.Edit)
        {
            object employeeNumber = DataBinder.Eval(FVPersone.DataItem, "EmployeeNumber");
            if (employeeNumber != null)
            {
                string en = employeeNumber.ToString().Trim();
                ListItem match = ddlEmployeeNumber.Items.FindByValue(en);
                if (match != null)
                    ddlEmployeeNumber.SelectedValue = en;
            }
        }
    }

    protected void FVPersone_ModeChanging(object sender, FormViewModeEventArgs e)
    {
        FVMode.Value = e.NewMode.ToString();
        if (e.CancelingEdit)
            Response.Redirect("Persons_lookup_list.aspx");
    }

    protected void FVPersone_ItemInserted(object sender, FormViewInsertedEventArgs e)
    {
        Response.Redirect("Persons_lookup_list.aspx");
    }

    protected void FVPersone_ItemUpdated(object sender, FormViewUpdatedEventArgs e)
    {
        Response.Redirect("Persons_lookup_list.aspx");
    }

    protected void DSpersons_Insert(object sender, SqlDataSourceCommandEventArgs e)
    {
        DropDownList ddlManager = (DropDownList)FVPersone.FindControl("DDLManager");
        DropDownList DDLEmployeeNumber = (DropDownList)FVPersone.FindControl("DDLEmployeeNumber");
        TextBox TBPractice = (TextBox)FVPersone.FindControl("TBPractice");

        e.Command.Parameters["@CreatedBy"].Value = CurrentSession.UserId;
        e.Command.Parameters["@CreationDate"].Value = DateTime.Now;
        e.Command.Parameters["@EmployeeNumber"].Value = DDLEmployeeNumber.SelectedValue;
        e.Command.Parameters["@Practice"].Value = string.IsNullOrWhiteSpace(TBPractice.Text) ? (object)DBNull.Value : TBPractice.Text;

        // AGGIUNTA MANUALE DEL MANAGER (Sostituisce il Bind)
        if (ddlManager != null && !string.IsNullOrEmpty(ddlManager.SelectedValue))
        {
            e.Command.Parameters["@Manager_id"].Value = int.Parse(ddlManager.SelectedValue);
        }
        else
        {
            e.Command.Parameters["@Manager_id"].Value = DBNull.Value;
        }
    }

    protected void DSpersons_Update(object sender, SqlDataSourceCommandEventArgs e)
    {
        DropDownList ddlManager = (DropDownList)FVPersone.FindControl("DDLManager");
        DropDownList DDLEmployeeNumber = (DropDownList)FVPersone.FindControl("DDLEmployeeNumber");
        TextBox TBPractice = (TextBox)FVPersone.FindControl("TBPractice");

        e.Command.Parameters["@LastModifiedBy"].Value = CurrentSession.UserId;
        e.Command.Parameters["@LastModificationDate"].Value = DateTime.Now;
        e.Command.Parameters["@EmployeeNumber"].Value = DDLEmployeeNumber.SelectedValue;
        e.Command.Parameters["@Practice"].Value = TBPractice.Text;

        // AGGIUNTA MANUALE DEL MANAGER (Sostituisce il Bind)
        if (ddlManager != null && !string.IsNullOrEmpty(ddlManager.SelectedValue))
        {
            e.Command.Parameters["@Manager_id"].Value = int.Parse(ddlManager.SelectedValue);
        }
        else
        {
            e.Command.Parameters["@Manager_id"].Value = DBNull.Value;
        }
    }

    protected void DDLManager_DataBound(object sender, EventArgs e)
    {
        DropDownList ddl = (DropDownList)sender;

        // Recuperiamo il valore dal database tramite il DataItem del FormView
        object valObj = DataBinder.Eval(FVPersone.DataItem, "Manager_id");

        if (valObj != null && valObj != DBNull.Value)
        {
            string val = valObj.ToString().Trim();
            if (string.IsNullOrEmpty(val)) return;

            // Se il valore non è in lista, aggiungiamo l'item mancante
            if (ddl.Items.FindByValue(val) == null)
            {
                ddl.Items.Add(new ListItem("Manager non attivo (ID: " + val + ")", val));
            }

            // Selezioniamo il valore
            ddl.SelectedValue = val;
        }
    }

}