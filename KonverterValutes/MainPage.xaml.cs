using System.Collections.ObjectModel; //Подключает пространство имён для работы с ObservableCollection
using System.ComponentModel; //Нужен для интерфейса INotifyPropertyChanged
using System.Windows.Input; //Для работы с командами (ICommand), которые используются вместо обработчиков событий
using RestSharp; // Библиотека для удобных HTTP-запросов. Здесь используется для скачивания JSON с курсами валют

namespace KonverterValutes
{
    public partial class MainPage : ContentPage
    {

        public MainPage() //ГЛАВНАЯ СТРАНИЦА
        {
            InitializeComponent(); //загружает XAML-разметку элементы интерфейса - Entry, Picker, DatePicker
            BindingContext = new MyViewModel();
        }
        public class MyViewModel : INotifyPropertyChanged //сообщать интерфейсу об изменениях свойств
        {
            private string _entryText1; //поля для хранения значений полей ввода
            private string _entryText2;
            private DateTime _date = DateTime.Now; //Текущая выбранная дата (по умолчанию — сегодня)
            private string charCode1 = ""; //Хранят выбранные коды валют
            private string charCode2 = "";
            private CurrencyService _currencyServiece = new CurrencyService(); //Экземпляр сервиса, который ходит в интернет и скачивает курсы валют
            public Dictionary<string, double> currencies { get; set; } =
                new Dictionary<string, double>();
            //Ключ(string) — код валюты "USD"
            //Значение(double) — сколько рублей стоит 1 единица этой валюты
            public ObservableCollection<string> currenciesList { get; set; } = //Список кодов валют для отображения в Picker
                new ObservableCollection<string>();
            public ICommand LoadCurrenciesCommand { get; } //Команда которая позволяет вручную перезагрузить курсы


            public MyViewModel() //При создании ViewModel сразу загружаем курсы валют
            {
                // Как запустить со старта 
                LoadCurrenciesAsync();
                charCode1 = ""; //Изначально валюты не выбраны
                charCode2 = "";
                LoadCurrenciesCommand = new Command(async () => await LoadCurrenciesAsync()); //Создаём команду, которая при нажатии будет заново загружать курсы
            }

            public async Task LoadCurrenciesAsync () //Метод загрузки курсов на выбранную дату
            {
                var currencies_ = await _currencyServiece.GetCurrenciesAsync(_date); //Получаем словарь курсов из сервиса
                var tempCode1 = charCode1;//Сохраняем текущие выбранные валюты, чтобы потом восстановить выбор
                var tempCode2 = charCode2;

                currencies.Clear(); //Очищаем старые данные
                currenciesList.Clear();

                foreach (var currency in currencies_) //Заполняем словарь и список кодов валют
                {
                    currencies.Add(currency.Key, currency.Value); // Добавляем в словарь: код валюты - курс к рублю
                    currenciesList.Add(currency.Key); //Добавляем только код валюты в ObservableCollection для отображения в Picker
                }
                SelectedCurrency1 = tempCode1;
                SelectedCurrency2 = tempCode2; //Пытаемся восстановить ранее выбранную вторую валюту (если её нет — останется пустой)
            }

            public string EntryText1
            {
                get => _entryText1;
                set
                {
                    if (_entryText1 == value) return;
                    _entryText1 = value;
                    if (value is string str && charCode1 != "" && charCode2 != "")
                    {
                        _entryText2 = ConvertTo(str, charCode1, charCode2).ToString();
                        OnPropertyChanged(nameof(EntryText2));
                    }
                    OnPropertyChanged(nameof(EntryText1));
                }
            }


            public string EntryText2
            {
                get => _entryText2;
                set
                {
                    if (_entryText2 == value) return;
                    _entryText2 = value;
                    OnPropertyChanged(nameof(EntryText2));
                }
            }



            public DateTime SelectedDate
            {
                get => _date;
                set
                {
                    if (_date == value) return;
                    _date = value;
                    LoadCurrenciesAsync(); // Загружаем курсы для новой даты

                    
                    string savedEntryText1 = EntryText1; // Сохраняем значение первого поля

                    // Пересчитываем второе поле на основе первого и новых курсов
                    if (!string.IsNullOrEmpty(savedEntryText1) && charCode1 != "" && charCode2 != "")
                    {
                        EntryText2 = ConvertTo(savedEntryText1, charCode1, charCode2).ToString();
                        OnPropertyChanged(nameof(EntryText2));
                    }

                    OnPropertyChanged(nameof(SelectedDate));
                }
            }



            public event PropertyChangedEventHandler? PropertyChanged; //Когда что-то меняется он обновляет это 
            protected virtual void OnPropertyChanged(string propertyName) //обновление интерфейса
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName)); //Без этой строки экран не узнает что данные изменилис
            }

            private double ConvertTo(string inputString, string firstChar, string secodChar)
            //Пытаемся превратить текст в  число
            //inputString — текст, который ввёл пользователь
            //firstChar — код первой валюты
            //secodChar — код второй валюты
            {
                if (!double.TryParse(inputString, out double num))
                {
                    return 0;
                }

                if (currencies.Count > 0 && firstChar != null && secodChar != null && firstChar != "" && secodChar != "")
                {
                    double k = currencies[firstChar] / currencies[secodChar];
                    //currencies[firstChar] — сколько рублей стоит 1 единица первой валюты
                    //currencies[secodChar] — сколько рублей стоит 1 единица второй валюты
                    return Math.Round(num * k, 2); // Округление до 2 знаков после запятой
                    //Умножаем введённую сумму (num) на коэффициент
                }
                return num;
            }

            //Эти свойства привязаны к двум Picker
            public string SelectedCurrency1
            {
                get => charCode1;
                set
                {
                    if (charCode1 != value)
                    {
                        charCode1 = value;
                        OnPropertyChanged(nameof(SelectedCurrency1));
                        // Конвертация только из первого поля во вторе
                        if (!string.IsNullOrEmpty(EntryText1) && charCode1 != "" && charCode2 != "")
                        {
                            EntryText2 = ConvertTo(EntryText1, charCode1, charCode2).ToString();
                            OnPropertyChanged(nameof(EntryText2));
                        }
                    }
                }
            }

            public string SelectedCurrency2
            {
                get => charCode2;
                set
                {
                    if (charCode2 != value)
                    {
                        charCode2 = value;
                        OnPropertyChanged(nameof(SelectedCurrency2));
                        // Конвертация только из первого поля во второе
                        if (!string.IsNullOrEmpty(EntryText1) && charCode1 != "" && charCode2 != "")
                        {
                            EntryText2 = ConvertTo(EntryText1, charCode1, charCode2).ToString();
                            OnPropertyChanged(nameof(EntryText2));
                        }
                    }
                }
            }


        }

    }


    public class CurrencyService
    {
        // Переменная для хранения полного адреса (URL), по которому будем скачивать данные
        private string ApiUrl = "";

        // Основная часть адреса сайта ЦБ РФ — никогда не меняется
        private const string BaseUrl = "https://www.cbr-xml-daily.ru/";

        // Главный метод: скачивает курсы валют на указанную дату
        // Возвращает словарь: код валюты → сколько рублей стоит 1 единица этой валюты
        public async Task<Dictionary<string, double>> GetCurrenciesAsync(DateTime _date)
        {
            // Формируем адрес для архивных курсов на выбранную дату
            // Например: https://www.cbr-xml-daily.ru/archive/2025/12/27/daily_json.js
            ApiUrl = BaseUrl + "/archive/" + _date.ToString("yyyy/MM/dd/").Replace(".", "/") + "/daily_json.js";

            // Создаём клиент для отправки запроса в интернет (библиотека RestSharp)
            var client = new RestClient(ApiUrl);

            // Создаём пустой запрос (нам ничего дополнительного не нужно передавать)
            var request = new RestRequest();

            // Отправляем запрос и ждём ответ (асинхронно — приложение не зависнет)
            // Ответ автоматически преобразуется в объект CurrencyResponse
            var response = await client.GetAsync<CurrencyResponse>(request);

            // Если на выбранную дату нет данных (например, выходной или праздник) — Valute будет null
            // Тогда идём назад по дням, пока не найдём дату с курсами
            while (response?.Valute == null)
            {
                // Отнимаем один день от текущей даты
                _date = _date.AddDays(-1);

                // Формируем новый адрес для предыдущей даты
                ApiUrl = BaseUrl + "/archive/" + _date.ToString("yyyy/MM/dd/").Replace(".", "/") + "/daily_json.js";

                // Создаём новый клиент с новым адресом
                client = new RestClient(ApiUrl);

                // Повторяем запрос
                response = await client.GetAsync<CurrencyResponse>(request);

                // Небольшая пауза 100 миллисекунд — чтобы не спамить сервер слишком быстро
                await Task.Delay(100);
            }

            // Если удалось найти дату с данными (Valute не null)
            if (response?.Valute != null)
            {
                // Создаём пустой словарь, куда будем складывать курсы
                Dictionary<string, double> res = new Dictionary<string, double>();

                // Получаем список всех кодов валют (USD, EUR, GBP и т.д.)
                var keys = response.Valute.Keys.ToList();

                // Получаем список всех объектов с информацией о валютах
                var values = response.Valute.Values.ToList();

                // Считаем, сколько валют всего
                int count = keys.Count;

                // Проходим по всем валютам в цикле
                for (int i = 0; i < count; i++)
                {
                    // Value — это курс за Nominal единиц валюты
                    // Например: для йены Nominal = 100, Value = 65.00 → значит 100 йен = 65 рублей
                    // Мы делим: 65 / 100 = 0.65 → 1 йена = 0.65 рубля
                    // Так мы приводим всё к цене за 1 единицу
                    res.Add(keys[i], values[i].Value / values[i].Nominal);
                }

                // Вручную добавляем рубль — 1 рубль = 1 рубль
                res.Add("Rub", 1);

                // Возвращаем готовый словарь с курсами
                return res;
            }

            // Если ничего не нашли (очень редкий случай) — возвращаем пустой словарь
            return new Dictionary<string, double>();
        }
    }

    // dateFormat - https://www.cbr-xml-daily.ru/daily_json.js
    // 
    public class CurrencyResponse
    {
        public Dictionary<string, CurrencyInfo> Valute { get; set; }
    }

    public class CurrencyInfo
    {
        public string ID { get; set; }
        public string NumCode { get; set; }
        public string CharCode { get; set; }
        public int Nominal { get; set; }
        public string Name { get; set; }
        public double Value { get; set; }
        public double Previous { get; set; }
    }

}



/*{
"Valute": {
    "USD": {
        "ID": "R01235",
      "NumCode": "840",
      "CharCode": "USD",
      "Nominal": 1,
      "Name": "Доллар США",
      "Value": 95.50,
      "Previous": 94.80
    },
    "EUR": { ... },
    "JPY": {
        "Nominal": 100,
      "Value": 65.00,
      ...
    }
}
}*/