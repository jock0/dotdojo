using System.Data.Common;

namespace DotDojo.Common.Application.Data;

/// <summary>Ouvre une connexion SQL pour les lectures écrites à la main avec Dapper (ADR 0006).</summary>
public interface IDbConnectionFactory
{
    /// <summary>Ouvre une connexion à la base du module ; l'appelant la ferme.</summary>
    ValueTask<DbConnection> OpenConnectionAsync();
}
