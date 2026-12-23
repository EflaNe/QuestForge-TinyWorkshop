namespace TinyWorkshop
{
    // Ana oyunda ilerlemenin hangi kayıt adaptörüyle saklanacağı (WorkshopSession inspector'ından seçilir).
    public enum SaveBackend
    {
        JsonFile,
        PlayerPrefs
    }
}
