using System;
using System.Collections.Generic;


public interface IMediator
{
    void Notify(Colleague sender, string ev, Document document = null);
}


public abstract class Colleague
{
    public IMediator Mediator { get; private set; }
    public void SetMediator(IMediator mediator) => Mediator = mediator;
}


public interface IDocumentState
{
    void Print(Document document);
    void AddToQueue(Document document);
    void CompletePrinting(Document document);
    void FailPrinting(Document document);
    void Reset(Document document);
}



public class NewState : IDocumentState
{
    public void Print(Document document)
    {
        document.Mediator.Notify(document, "RequestPrint", document);
    }

    public void AddToQueue(Document document)
    {
        document.Mediator.Notify(document, "AddToQueue", document);
    }

    public void CompletePrinting(Document document)
    {
        Console.WriteLine("[FSM: New] Нельзя завершить печать нового документа.");
    }

    public void FailPrinting(Document document)
    {
        Console.WriteLine("[FSM: New] Нельзя вызвать ошибку для нового документа.");
    }

    public void Reset(Document document)
    {
        Console.WriteLine("[FSM: New] Документ уже в новом состоянии, сброс не нужен.");
    }
}

public class PrintingState : IDocumentState
{
    public void Print(Document document)
    {
        Console.WriteLine("[FSM: Printing] Документ уже печатается.");
    }

    public void AddToQueue(Document document)
    {
        Console.WriteLine("[FSM: Printing] Нельзя добавить печатающийся документ в очередь.");
    }

    public void CompletePrinting(Document document)
    {
        document.SetState(new DoneState());
        Console.WriteLine("[FSM: Printing -> Done] Печать успешно завершена.");
    }

    public void FailPrinting(Document document)
    {
        document.SetState(new ErrorState());
        Console.WriteLine("[FSM: Printing -> Error] Произошла ошибка печати.");
    }

    public void Reset(Document document)
    {
        Console.WriteLine("[FSM: Printing] Сброс печатающегося документа невозможен.");
    }
}

public class DoneState : IDocumentState
{
    public void Print(Document document)
    {
        Console.WriteLine("[FSM: Done] Документ уже напечатан.");
    }

    public void AddToQueue(Document document)
    {
        Console.WriteLine("[FSM: Done] Нельзя добавить завершённый документ в очередь.");
    }

    public void CompletePrinting(Document document)
    {
        Console.WriteLine("[FSM: Done] Печать уже была завершена.");
    }

    public void FailPrinting(Document document)
    {
        Console.WriteLine("[FSM: Done] Нельзя вызвать ошибку для завершённого документа.");
    }

    public void Reset(Document document)
    {
        Console.WriteLine("[FSM: Done] Сброс завершённого документа не предусмотрен.");
    }
}

public class ErrorState : IDocumentState
{
    public void Print(Document document)
    {
        Console.WriteLine("[FSM: Error] Печать невозможна из-за ошибки. Сначала сбросьте документ (Reset).");
    }

    public void AddToQueue(Document document)
    {
        Console.WriteLine("[FSM: Error] Нельзя добавить в очередь из-за ошибки. Сначала сбросьте документ.");
    }

    public void CompletePrinting(Document document)
    {
        Console.WriteLine("[FSM: Error] Ошибка не устранена.");
    }

    public void FailPrinting(Document document)
    {
        Console.WriteLine("[FSM: Error] Документ уже в состоянии ошибки.");
    }

    public void Reset(Document document)
    {
        document.SetState(new NewState());
        Console.WriteLine("[FSM: Error -> New] Документ сброшен и готов к повторной отправке.");
    }
}



public class Document : Colleague
{
    public string Title { get; }
    private IDocumentState State { get; set; }

    public Document(string title)
    {
        Title = title;
        State = new NewState();
    }


    public void SetState(IDocumentState state) => State = state;

    public void Print() => State.Print(this);
    public void AddToQueue() => State.AddToQueue(this);
    public void CompletePrinting() => State.CompletePrinting(this);
    public void FailPrinting() => State.FailPrinting(this);
    public void Reset() => State.Reset(this);
}



public class Printer : Colleague
{
    public bool SimulateFailure { get; set; } = false;

    public void StartPrint(Document document)
    {
        Console.WriteLine($"  [Принтер] Начинаю физическую печать '{document.Title}'...");

        if (SimulateFailure)
        {
            SimulateFailure = false;
            Console.WriteLine("  [Принтер] !!! Сбой оборудования !!!");
            Mediator.Notify(this, "PrintFailed", document);
        }
        else
        {
            Console.WriteLine("  [Принтер] Печать прошла успешно.");
            Mediator.Notify(this, "PrintSuccess", document);
        }
    }
}



public class PrintQueue : Colleague
{
    private readonly Queue<Document> _queue = new Queue<Document>();

    public void EnqueueItem(Document document)
    {
        _queue.Enqueue(document);
        Mediator.Notify(this, "Enqueued", document);
    }

    public Document DequeueItem() => _queue.Dequeue();
    public bool IsEmpty => _queue.Count == 0;
}


public class Logger : Colleague
{
    public void WriteMessage(string message)
    {
        Console.WriteLine($"[LOG] {message}");
    }
}



public class Dispatcher : Colleague
{
    public void CommandProcessQueue()
    {
        Mediator.Notify(this, "ProcessQueue");
    }
}



public class PrintSystemMediator : IMediator
{
    private readonly Printer _printer;
    private readonly PrintQueue _queue;
    private readonly Logger _logger;

    public PrintSystemMediator(Printer printer, PrintQueue queue, Logger logger)
    {
        _printer = printer;
        _queue = queue;
        _logger = logger;


        _printer.SetMediator(this);
        _queue.SetMediator(this);
        _logger.SetMediator(this);
    }

    public void Notify(Colleague sender, string ev, Document document = null)
    {
        switch (ev)
        {
            case "AddToQueue":
                _queue.EnqueueItem(document);
                break;

            case "Enqueued":
                _logger.WriteMessage($"Документ '{document.Title}' помещён в очередь.");
                break;

            case "RequestPrint":

                document.SetState(new PrintingState());
                Console.WriteLine($"[Mediator] Запуск печати документа '{document.Title}'");
                _printer.StartPrint(document);
                break;

            case "ProcessQueue":
                if (_queue.IsEmpty)
                {
                    _logger.WriteMessage("Очередь пуста.");
                    return;
                }
                var nextDoc = _queue.DequeueItem();
                nextDoc.SetMediator(this);
                nextDoc.Print();
                break;

            case "PrintSuccess":
                document.CompletePrinting();
                _logger.WriteMessage($"Успешно напечатан '{document.Title}'.");
                break;

            case "PrintFailed":
                document.FailPrinting();
                _logger.WriteMessage($"ОШИБКА печати '{document.Title}'.");
                break;

            default:
                Console.WriteLine($"[Mediator] Неизвестное событие: {ev}");
                break;
        }
    }
}


class Program
{
    static void Main()
    {
        Console.WriteLine("=== Система управления очередью печати ===\n");

        var logger = new Logger();
        var printer = new Printer();
        var queue = new PrintQueue();
        var dispatcher = new Dispatcher();


        var mediator = new PrintSystemMediator(printer, queue, logger);


        dispatcher.SetMediator(mediator);


        var doc1 = new Document("Отчёт за квартал");
        var doc2 = new Document("Презентация проекта");
        var doc3 = new Document("Счёт-фактура");


        doc1.SetMediator(mediator);
        doc2.SetMediator(mediator);
        doc3.SetMediator(mediator);

        Console.WriteLine("\n--- Сценарий 1: Успешная печать ---");
        doc1.AddToQueue();
        doc3.AddToQueue();
        dispatcher.CommandProcessQueue();
        dispatcher.CommandProcessQueue();

        Console.WriteLine("\n--- Сценарий 2: Ошибка принтера и восстановление ---");
        doc2.AddToQueue();
        printer.SimulateFailure = true;
        dispatcher.CommandProcessQueue();

        Console.WriteLine("--- Повторная отправка после сброса ---");
        doc2.Reset();
        doc2.AddToQueue();
        dispatcher.CommandProcessQueue();

        Console.WriteLine("\n--- Итоговое состояние ---");
        doc1.Print();
        doc2.Print();
        doc3.Print();

        Console.WriteLine("\nНажмите любую клавишу для выхода...");
        Console.ReadKey();
    }
}