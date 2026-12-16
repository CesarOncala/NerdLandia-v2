namespace NerdLandia.Domain.Lists;

/// <summary>Limits shared by the domain, the validators and the API documentation.</summary>
public static class ListRules
{
    public const string FavoritesName = "Favoritos";
    public const string SteamLibraryName = "Biblioteca Steam";
    public const int NameMaxLength = 60;
    public const int DescriptionMaxLength = 280;
    public const int MaxListsPerUser = 50;
    public const int MaxItemsPerList = 1000;
    public const int RatingMin = 1;
    public const int RatingMax = 5;
    public const int ReviewMaxLength = 2000;
    public const int TitleMaxLength = 300;
    public const int UrlMaxLength = 500;
    public const int MaxGenresPerItem = 20;
}
