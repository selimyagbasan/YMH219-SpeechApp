namespace SpeechApp;

// Seçilen dilin model dosyaları eksik olduğunda fırlatılır
public class ModelNotFoundException : Exception
{
    public ModelNotFoundException(SpeechLanguage language, string folder)
        : base($"{language.Name} konuşma modeli bulunamadı.\n\n" +
               $"{language.ModelFolder}.zip dosyasını indirip projenin models klasörüne çıkarın, " +
               $"sonra projeyi yeniden derleyin. Adımlar README dosyasındadır.\n\nAranan klasör:\n{folder}")
    {
    }
}
