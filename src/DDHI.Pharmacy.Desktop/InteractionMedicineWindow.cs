using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DDHI.Pharmacy.Contracts;
namespace DDHI.Pharmacy.Desktop;
public sealed class InteractionMedicineWindow:Window
{
    public CustomMedication? Result{get;private set;}
    public InteractionMedicineWindow(InteractionIdentity identity,CustomMedication? prior,string enteredName="")
    {
        Title="Review medicine identity";Width=680;Height=720;MaxHeight=SystemParameters.WorkArea.Height;WindowStartupLocation=WindowStartupLocation.CenterOwner;Background=Brushes.White;
        var root=new DockPanel{Margin=new Thickness(24)};Content=root;var buttons=new WrapPanel();DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);var confirm=new Button{Content="Add confirmed medicine"};buttons.Children.Add(confirm);var cancel=new Button{Content="Cancel"};buttons.Children.Add(cancel);cancel.Click+=(_,_)=>DialogResult=false;
        var body=new StackPanel();root.Children.Add(new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});ClinicalPresentation.Heading(body,Title,23);ClinicalPresentation.Line(body,"Entered name: "+(prior?.EnteredName.Length>0?prior.EnteredName:enteredName.Length>0?enteredName:identity.Name));
        ClinicalPresentation.Heading(body,identity.Name,18);
        ClinicalPresentation.Line(body,"Brand: "+(identity.Brand.Length>0?identity.Brand:"Not separately established"));ClinicalPresentation.Line(body,$"Strength: {identity.Strength}\nForm: {identity.Form}\nRoute: {identity.Route}");
        ClinicalPresentation.Heading(body,"Active ingredients",17);if(identity.Ingredients.Length==0)ClinicalPresentation.Line(body,"UNRESOLVED — ingredients are not established.",Brushes.DarkRed);foreach(var ingredient in identity.Ingredients)ClinicalPresentation.Line(body,"• "+ingredient.Name);
        ClinicalPresentation.Line(body,"Identity source/version: "+identity.SourceVersion);if(identity.SourceUrl.Length>0)ClinicalPresentation.SourceLink(body,"Open identity source",identity.SourceUrl);ClinicalPresentation.Line(body,identity.Notice,identity.Resolved?Brushes.DarkSlateGray:Brushes.DarkRed);
        var reviewed=new CheckBox{Content=new TextBlock{Text="I reviewed the exact medicine against the package/prescription. Unresolved names remain unverified.",TextWrapping=TextWrapping.Wrap},Margin=new Thickness(0,10,0,10)};body.Children.Add(reviewed);
        TextBox Field(string name,string value){ClinicalPresentation.Line(body,name);var box=new TextBox{Text=value};body.Children.Add(box);return box;}
        var strength=Field("Strength (optional)",prior?.Strength.Length>0?prior.Strength:identity.Strength);var perDose=Field("Dose per administration (optional; include the unit; no conversion inferred)",prior?.DosePerAdministration??"");var duration=Field("Treatment duration (optional)",prior?.Duration??"");var indication=Field("Therapeutic indication (optional; no patient identifiers)",prior?.Indication??"");
        var dose=Field("Total daily dose (optional)",prior?.DailyDose?.ToString(CultureInfo.InvariantCulture)??"");var unit=Field("Explicit dose unit (required when dose entered)",prior?.DoseUnit??"");var route=Field("Route (optional)",prior?.Route??"");var frequency=Field("Frequency (optional)",prior?.Frequency??"");
        ClinicalPresentation.Line(body,"Selecting a medicine is reference input only. It does not approve a prescription, substitution or dispensing.");
        confirm.Click+=(_,_)=>{
            if(reviewed.IsChecked!=true){MessageBox.Show(this,"Review and confirm the medicine identity first.");return;}
            decimal? amount=null;if(dose.Text.Trim().Length>0){if(!decimal.TryParse(dose.Text,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var n)||n<=0||n>100000000||decimal.Round(n,6)!=n||string.IsNullOrWhiteSpace(unit.Text)){MessageBox.Show(this,"Enter a positive daily dose with an explicit unit, or leave dose empty if unknown.");return;}amount=n;}
            if(unit.Text.Length>40||route.Text.Length>100||frequency.Text.Length>100||strength.Text.Length>120||perDose.Text.Length>120||duration.Text.Length>120||indication.Text.Length>300){MessageBox.Show(this,"Shorten the unit, route or frequency value.");return;}
            Result=new(identity.Key,true,amount,unit.Text.Trim(),route.Text.Trim(),frequency.Text.Trim(),prior?.EnteredName.Length>0?prior.EnteredName:enteredName.Length>0?enteredName:identity.Name,strength.Text.Trim(),perDose.Text.Trim(),duration.Text.Trim(),indication.Text.Trim());DialogResult=true;
        };
    }
}
