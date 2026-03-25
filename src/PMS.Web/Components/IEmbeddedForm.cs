namespace PMS.Web.Components;

public interface IEmbeddedForm
{
    bool IsEditMode { get; }
    bool IsViewMode { get; }
    bool IsSaving { get; }
    bool HasDirtyFields { get; }
    Task EnterEditMode();
    Task Save();
    Task CancelEdit();
}
