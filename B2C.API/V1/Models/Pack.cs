namespace B2C.API.V1.Models
{
    // Класс в который должны упаковываться все коллекции
    // перед отправкой их клиенту. Необходимо для совместимости с
    // OData + дополнительно можно использовать для добавления
    // вспомогательной информации (например при реализации пагинтора)

    /// <summary>
    /// Упаковка коллекции для ответа
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public class Pack<T>
    {
        public T Value { get; set; }

        #region Controllers
        public Pack() { }

        public Pack(T value)
        {
            Value = value;
        }
        #endregion
    }
}
