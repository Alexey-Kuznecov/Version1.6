
using Moq;
using UnityCommander.Common.Diagnostic;
using UnityCommander.Index.Abstractions;
using UnityCommander.Index.Indexing;
using UnityCommander.Index.Tests.Indexing.Data;

namespace UnityCommander.Index.Tests.Indexing
{
    public class FileIndexChangeQueueTests
    {
        [SetUp]
        public void Setup()
        {
        }

        #region Группа №1 — одиночные события

        [Test]
        [Description(
        "Created: добавление нового файла. " +
        "Очередь должна содержать одну запись Created с путём файла.")]
        public void Created_ShouldAddChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Changed: изменение существующего файла. " +
            "Очередь должна содержать одну запись Changed.")]
        public void Changed_ShouldAddChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Changed));
        }

        [Test]
        [Description(
            "Deleted: удаление существующего файла. " +
            "Очередь должна содержать одну запись Deleted.")]
        public void Deleted_ShouldAddChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Renamed: переименование существующего файла. " +
            "Очередь должна сохранить исходный и конечный пути.")]
        public void Renamed_ShouldAddChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        #endregion

        #region Группа №2 — повторяющиеся события

        [Test]
        [Description(
            "Created → Created: повторное событие создания одного файла. " +
            "В очереди должна остаться одна запись Created.")]
        public void Created_MultipleTimes_ShouldKeepCreated()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Changed → Changed → Changed: многократное изменение одного файла. " +
            "В очереди должна остаться одна запись Changed.")]
        public void Changed_MultipleTimes_ShouldKeepChanged()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Changed));
        }

        [Test]
        [Description(
            "Deleted → Deleted: повторное событие удаления одного файла. " +
            "В очереди должна остаться одна запись Deleted.")]
        public void Deleted_MultipleTimes_ShouldKeepDeleted()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Deleted));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Rename A → B → C → D: несколько последовательных переименований. " +
            "Очередь должна сохранить исходный путь A и конечный путь D.")]
        public void Renamed_MultipleTimes_ShouldKeepOriginalAndFinalPaths()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileD,
                IndexChangeType.Renamed,
                TestPaths.FileC));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileD,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        #endregion

        #region Группа №3 — Создание файла и последующие события

        [Test]
        [Description(
            "Created → Changed: созданный файл изменяется. " +
            "Запись должна остаться Created, поскольку файл ещё не существовал до начала последовательности.")]
        public void Created_Changed_ShouldKeepCreated()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Created → Changed → Changed: созданный файл изменяется несколько раз. " +
            "Все изменения должны объединиться в одну запись Created.")]
        public void Created_Changed_Changed_ShouldKeepCreated()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Created → Deleted: созданный файл удаляется до обработки очереди. " +
            "Обе операции должны взаимно компенсироваться, запись должна исчезнуть.")]
        public void Created_Deleted_ShouldRemoveChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Deleted));

            AssertQueue(queue);
        }

        [Test]
        [Description(
            "Created → Changed → Deleted: созданный файл изменяется, а затем удаляется. " +
            "Вся последовательность должна свестись к отсутствию записи в очереди.")]
        public void Created_Changed_Deleted_ShouldRemoveChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Deleted));

            AssertQueue(queue);
        }

        [Test]
        [Description(
            "Created → Renamed: созданный файл переименовывается. " +
            "Тип записи должен остаться Created, а путь должен обновиться на новое имя.")]
        public void Created_Renamed_ShouldKeepCreatedWithNewPath()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Created → Renamed → Changed: созданный файл переименовывается, затем изменяется. " +
            "Запись должна остаться Created с новым путём.")]
        public void Created_Renamed_Changed_ShouldKeepCreatedWithNewPath()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Created → Renamed → Renamed: созданный файл переименовывается несколько раз. " +
            "Запись должна остаться Created, а путь должен указывать на последнее имя.")]
        public void Created_Renamed_Renamed_ShouldKeepCreatedWithFinalPath()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Created → Renamed → Deleted: созданный файл переименовывается, а затем удаляется. " +
            "Вся последовательность должна свестись к отсутствию записи в очереди.")]
        public void Created_Renamed_Deleted_ShouldRemoveChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Deleted));

            AssertQueue(queue);
        }

        #endregion

        #region Группа №4 — Изменение существующего файла

        [Test]
        [Description(
            "Changed → Changed: существующий файл изменяется несколько раз. " +
            "В очереди должна остаться одна запись Changed.")]
        public void Changed_Changed_ShouldKeepChanged()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Changed));
        }

        [Test]
        [Description(
            "Changed → Deleted: существующий файл изменяется, а затем удаляется. " +
            "Итоговая запись должна иметь тип Deleted.")]
        public void Changed_Deleted_ShouldProduceDeleted()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Changed → Renamed: существующий файл изменяется, а затем переименовывается. " +
            "В очереди должна остаться запись Renamed с исходным и новым путями.")]
        public void Changed_Renamed_ShouldProduceRename()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Changed → Renamed → Changed: существующий файл изменяется, переименовывается, " +
            "а затем снова изменяется. Итоговая запись должна сохранить Renamed.")]
        public void Changed_Renamed_Changed_ShouldKeepRename()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Changed → Renamed → Deleted: существующий файл изменяется, переименовывается, " +
            "а затем удаляется. Итоговая запись должна отражать удаление исходного файла.")]
        public void Changed_Renamed_Deleted_ShouldProduceDeleted()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        #endregion

        #region Группа №5 — Переименование существующего файла

        [Test]
        [Description(
            "Renamed → Changed: существующий файл переименовывается, а затем изменяется. " +
            "В очереди должна остаться запись Renamed с первоначальным и конечным путями.")]
        public void Renamed_Changed_ShouldKeepRename()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Renamed A → B → C: существующий файл переименовывается дважды. " +
            "В очереди должна остаться одна запись с исходным путём A и конечным путём C.")]
        public void Renamed_Renamed_ShouldKeepOriginalAndFinalPaths()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Renamed → Deleted: существующий файл переименовывается, а затем удаляется. " +
            "Итоговая запись должна содержать Deleted и первоначальный путь файла.")]
        public void Renamed_Deleted_ShouldProduceDeleted()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Renamed → Created: после переименования на том же пути приходит Created. " +
            "Проверяем фактическое объединение этих событий текущей реализацией очереди.")]
        public void Renamed_Created_ShouldProduceChanged()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Changed));
        }

        #endregion

        #region Группа №6 — Сложные последовательности одного файла

        [Test]
        [Description(
            "Changed → Renamed → Changed → Renamed → Changed: существующий файл " +
            "изменяется, дважды переименовывается и снова изменяется. " +
            "Очередь должна сохранить исходный и конечный пути.")]
        public void Changed_Renamed_Changed_Renamed_Changed_ShouldKeepOriginalAndFinalPaths()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Renamed A → B → C → D → Changed: существующий файл трижды переименовывается, " +
            "после чего изменяется. Итоговая запись должна сохранить исходный путь A " +
            "и конечный путь D.")]
        public void Renamed_ThreeTimes_Changed_ShouldKeepOriginalAndFinalPaths()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileD,
                IndexChangeType.Renamed,
                TestPaths.FileC));

            queue.Enqueue(new IndexChange(
                TestPaths.FileD,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileD,
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Created → Changed → Renamed → Changed → Renamed → Changed: новый файл " +
            "проходит несколько изменений и переименований. Тип записи должен остаться " +
            "Created, а путь должен соответствовать последнему имени.")]
        public void Created_ComplexSequence_ShouldKeepCreatedWithFinalPath()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Renamed → Renamed → Changed → Deleted: существующий файл дважды " +
            "переименовывается, изменяется и удаляется. Итоговая запись должна " +
            "содержать Deleted с первоначальным путём.")]
        public void Renamed_Renamed_Changed_Deleted_ShouldProduceDeletedWithOriginalPath()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Created → Renamed → Renamed → Deleted: новый файл дважды переименовывается, " +
            "а затем удаляется. Вся последовательность должна взаимно компенсироваться.")]
        public void Created_Renamed_Renamed_Deleted_ShouldRemoveChange()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Deleted));

            AssertQueue(queue);
        }

        #endregion

        #region Группа №7 — Несколько независимых файлов

        [Test]
        [Description(
            "Three independent files: в очередь добавляются Created, Changed и Deleted " +
            "для трёх разных файлов. Каждая запись должна сохраниться независимо.")]
        public void MultipleFiles_DifferentEvents_ShouldKeepIndependentChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Changed),
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Interleaved events: события разных файлов поступают вперемешку. " +
            "Повторное изменение и удаление одного файла не должны затрагивать запись другого.")]
        public void MultipleFiles_InterleavedEvents_ShouldMergeIndependently()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Deleted));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Deleted),
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Two independent renames: два разных существующих файла переименовываются. " +
            "Их исходные и конечные пути должны сохраняться независимо.")]
        public void MultipleFiles_Renamed_ShouldKeepIndependentPaths()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileD,
                IndexChangeType.Renamed,
                TestPaths.FileC));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileB,
                    IndexChangeType.Renamed,
                    TestPaths.FileA),
                new IndexChange(
                    TestPaths.FileD,
                    IndexChangeType.Renamed,
                    TestPaths.FileC));
        }

        [Test]
        [Description(
            "Two independent rename chains: два файла переименовываются несколько раз, " +
            "причём события их переименования чередуются. Каждая цепочка должна сохранить " +
            "свои исходный и конечный пути.")]
        public void MultipleFiles_InterleavedRenames_ShouldKeepIndependentChains()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA));

            queue.Enqueue(new IndexChange(
                TestPaths.FileE,
                IndexChangeType.Renamed,
                TestPaths.FileD));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Renamed,
                TestPaths.FileB));

            queue.Enqueue(new IndexChange(
                TestPaths.FileF,
                IndexChangeType.Renamed,
                TestPaths.FileE));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileC,
                    IndexChangeType.Renamed,
                    TestPaths.FileA),
                new IndexChange(
                    TestPaths.FileF,
                    IndexChangeType.Renamed,
                    TestPaths.FileD));
        }

        #endregion

        #region Группа №8 — Родительские папки и дочерние файлы

        [Test]
        [Description(
            "Created folder → Created child file: создаётся каталог, затем файл внутри него. " +
            "Обе записи должны присутствовать в очереди независимо.")]
        public void CreatedFolder_CreatedChildFile_ShouldKeepBothChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderA,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Created folder → Changed child file: создаётся каталог, затем изменяется файл " +
            "внутри него. Записи родителя и дочернего файла должны обрабатываться независимо.")]
        public void CreatedFolder_ChangedChildFile_ShouldKeepBothChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderA,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Changed));
        }

        [Test]
        [Description(
            "Changed child file → Deleted parent folder: сначала изменяется файл внутри " +
            "каталога, затем удаляется сам каталог. Проверяем, удаляет ли очередь запись " +
            "дочернего файла при удалении родителя.")]
        public void ChangedChildFile_DeletedParentFolder_ShouldKeepActualQueueBehavior()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderA,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Changed),
                new IndexChange(
                    TestPaths.FolderA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Created child file → Deleted parent folder: создаётся файл внутри каталога, " +
            "после чего удаляется родительский каталог. Проверяем, компенсирует ли удаление " +
            "родителя накопленное событие создания дочернего файла.")]
        public void CreatedChildFile_DeletedParentFolder_ShouldKeepActualQueueBehavior()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderA,
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Multiple child files: в одном каталоге создаются два файла и изменяется третий. " +
            "Каждый дочерний элемент должен иметь собственную запись, не затрагивая остальные.")]
        public void MultipleChildFiles_ShouldKeepIndependentChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile2,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderASubFile,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderA,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderAFile2,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderASubFile,
                    IndexChangeType.Changed));
        }

        #endregion

        #region Группа №9 —  Переименование родительских папок

        [Test]
        [Description(
            "Renamed empty folder: проверяем, что переименование каталога " +
            "без предварительных событий создаёт одну запись Renamed.")]
        public void EmptyFolder_Renamed_ShouldProduceRename()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamed,
                IndexChangeType.Renamed,
                TestPaths.FolderA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderARenamed,
                    IndexChangeType.Renamed,
                    TestPaths.FolderA));
        }

        [Test]
        [Description(
            "Changed child → Renamed parent: проверяем, сохраняется ли накопленное " +
            "изменение дочернего файла после переименования родительского каталога.")]
        public void ChangedChild_RenamedParent_ShouldKeepBothChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamed,
                IndexChangeType.Renamed,
                TestPaths.FolderA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Changed),
                new IndexChange(
                    TestPaths.FolderARenamed,
                    IndexChangeType.Renamed,
                    TestPaths.FolderA));
        }

        [Test]
        [Description(
            "Created child → Renamed parent: проверяем, сохраняется ли событие " +
            "создания дочернего файла после переименования родительского каталога.")]
        public void CreatedChild_RenamedParent_ShouldKeepBothChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamed,
                IndexChangeType.Renamed,
                TestPaths.FolderA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Created),
                new IndexChange(
                    TestPaths.FolderARenamed,
                    IndexChangeType.Renamed,
                    TestPaths.FolderA));
        }

        [Test]
        [Description(
            "Parent renamed multiple times: проверяем, что несколько переименований " +
            "одного каталога объединяются в одну операцию с исходным и конечным путями.")]
        public void ParentFolder_RenamedMultipleTimes_ShouldKeepOriginalAndFinalPaths()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamed,
                IndexChangeType.Renamed,
                TestPaths.FolderA));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamedAgain,
                IndexChangeType.Renamed,
                TestPaths.FolderARenamed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderARenamedAgain,
                    IndexChangeType.Renamed,
                    TestPaths.FolderA));
        }

        [Test]
        [Description(
            "Renamed parent → Changed child at new path: проверяем, сопоставляет ли " +
            "очередь новый путь дочернего файла с ранее накопленными событиями.")]
        public void RenamedParent_ChangedChildAtNewPath_ShouldKeepSeparateChanges()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FolderAFile1,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamed,
                IndexChangeType.Renamed,
                TestPaths.FolderA));

            queue.Enqueue(new IndexChange(
                TestPaths.FolderARenamedFile1,
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FolderAFile1,
                    IndexChangeType.Changed),
                new IndexChange(
                    TestPaths.FolderARenamed,
                    IndexChangeType.Renamed,
                    TestPaths.FolderA),
                new IndexChange(
                    TestPaths.FolderARenamedFile1,
                    IndexChangeType.Changed));
        }

        #endregion

        #region Группа №9 — Граничные случаи и пути

        [Test]
        [Description(
        "Case-insensitive paths: проверяем, что пути, отличающиеся только " +
        "регистром символов, распознаются как один путь.")]
        public void Paths_DifferentByCase_ShouldBeTreatedAsSame()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA.ToUpperInvariant(),
                IndexChangeType.Changed));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Case-only rename: проверяем поведение переименования, при котором " +
            "исходный и конечный пути отличаются только регистром.")]
        public void Renamed_PathDifferentByCase_ShouldKeepCorrectMapping()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA.ToUpperInvariant(),
                IndexChangeType.Renamed,
                TestPaths.FileA));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA.ToUpperInvariant(),
                    IndexChangeType.Renamed,
                    TestPaths.FileA));
        }

        [Test]
        [Description(
            "Mixed path casing: проверяем, что последовательные операции " +
            "с одним путём, записанным в разном регистре, объединяются.")]
        public void SameFile_OperationsWithDifferentPathCasing_ShouldMerge()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileA.ToUpperInvariant(),
                IndexChangeType.Deleted));

            AssertQueue(
                queue,
                new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Deleted));
        }

        [Test]
        [Description(
            "Rename without OldPath: проверяем, что переименование без исходного " +
            "пути приводит к ArgumentException.")]
        public void Rename_WithoutOldPath_ShouldThrow()
        {
            var queue = CreateQueue();

            Assert.Throws<ArgumentException>(() =>
                queue.Enqueue(new IndexChange(
                    TestPaths.FileA,
                    IndexChangeType.Renamed)));
        }

        [Test]
        [Description(
            "Null change: проверяем, что передача null в Enqueue приводит " +
            "к ArgumentNullException.")]
        public void NullChange_ShouldThrow()
        {
            var queue = CreateQueue();

            Assert.Throws<ArgumentNullException>(() =>
                queue.Enqueue(null!));

            Assert.That(queue.Count, Is.EqualTo(0));
        }

        [Test]
        [Description(
            "Empty path: фиксируем фактическое поведение очереди при передаче " +
            "изменения с пустым путём.")]
        public void EmptyPath_ShouldBeHandled()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                string.Empty,
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    string.Empty,
                    IndexChangeType.Created));
        }

        [Test]
        [Description(
            "Whitespace path: фиксируем фактическое поведение очереди при передаче " +
            "изменения, путь которого состоит из пробелов.")]
        public void WhitespacePath_ShouldBeHandled()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                "   ",
                IndexChangeType.Created));

            AssertQueue(
                queue,
                new IndexChange(
                    "   ",
                    IndexChangeType.Created));
        }

        #endregion

        #region Группа №10 —  Извлечение из пустой очереди

        [Test]
        [Description("Извлечение из пустой очереди должно вернуть false и null.")]
        public void EmptyQueue_TryDequeue_ShouldReturnFalse()
        {
            var queue = CreateQueue();

            Assert.That(queue.TryDequeue(out var change), Is.False);
            Assert.That(change, Is.Null);
            Assert.That(queue.Count, Is.EqualTo(0));
        }

        [Test]
        [Description("Изменения должны извлекаться в порядке добавления.")]
        public void TryDequeue_ShouldReturnChangesInInsertionOrder()
        {
            var queue = CreateQueue();

            var changeA = new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created);

            var changeB = new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed);

            var changeC = new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Deleted);

            queue.Enqueue(changeA);
            queue.Enqueue(changeB);
            queue.Enqueue(changeC);

            Assert.That(queue.TryDequeue(out var actualA), Is.True);
            Assert.That(actualA, Is.EqualTo(changeA));

            Assert.That(queue.TryDequeue(out var actualB), Is.True);
            Assert.That(actualB, Is.EqualTo(changeB));

            Assert.That(queue.TryDequeue(out var actualC), Is.True);
            Assert.That(actualC, Is.EqualTo(changeC));

            Assert.That(queue.Count, Is.EqualTo(0));
        }

        [Test]
        [Description("Count должен уменьшаться после каждого извлечения.")]
        public void TryDequeue_ShouldDecreaseCount()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Deleted));

            Assert.That(queue.Count, Is.EqualTo(3));

            queue.TryDequeue(out _);
            Assert.That(queue.Count, Is.EqualTo(2));

            queue.TryDequeue(out _);
            Assert.That(queue.Count, Is.EqualTo(1));

            queue.TryDequeue(out _);
            Assert.That(queue.Count, Is.EqualTo(0));
        }

        [Test]
        [Description("После извлечения всех изменений очередь должна остаться пустой.")]
        public void TryDequeue_AllChanges_ShouldLeaveQueueEmpty()
        {
            var queue = CreateQueue();

            queue.Enqueue(new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created));

            queue.Enqueue(new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed));

            queue.Enqueue(new IndexChange(
                TestPaths.FileC,
                IndexChangeType.Deleted));

            while (queue.TryDequeue(out _))
            {
            }

            Assert.That(queue.Count, Is.EqualTo(0));
            Assert.That(queue.TryDequeue(out var change), Is.False);
            Assert.That(change, Is.Null);
        }

        [Test]
        [Description("После извлечения новых изменений очередь должна принимать новые записи.")]
        public void EnqueueAfterDequeue_ShouldAddNewChange()
        {
            var queue = CreateQueue();

            var firstChange = new IndexChange(
                TestPaths.FileA,
                IndexChangeType.Created);

            var secondChange = new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed);

            queue.Enqueue(firstChange);

            Assert.That(queue.TryDequeue(out var actual), Is.True);
            Assert.That(actual, Is.EqualTo(firstChange));
            Assert.That(queue.Count, Is.EqualTo(0));

            queue.Enqueue(secondChange);

            Assert.That(queue.Count, Is.EqualTo(1));
            AssertQueue(queue, secondChange);
        }

        [Test]
        [Description("После извлечения Rename внутренние соответствия путей должны удаляться.")]
        public void DequeueRenamedChange_ShouldRemovePathMappings()
        {
            var queue = CreateQueue();

            var rename = new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Renamed,
                TestPaths.FileA);

            queue.Enqueue(rename);

            Assert.That(queue.TryDequeue(out var actual), Is.True);
            Assert.That(actual, Is.EqualTo(rename));
            Assert.That(queue.Count, Is.EqualTo(0));

            var changed = new IndexChange(
                TestPaths.FileB,
                IndexChangeType.Changed);

            queue.Enqueue(changed);

            AssertQueue(queue, changed);
        }

        #endregion

        private static void AssertQueue(
            FileIndexChangeQueue queue,
            params IndexChange[] expected)
        {
            Assert.That(queue.Count, Is.EqualTo(expected.Length));

            foreach (var expectedChange in expected)
            {
                Assert.That(
                    queue.TryDequeue(out var actual),
                    Is.True);

                Assert.That(actual, Is.EqualTo(expectedChange));
            }

            Assert.That(queue.Count, Is.EqualTo(0));

            Assert.That(
                queue.TryDequeue(out var empty),
                Is.False);

            Assert.That(empty, Is.Null);
        }

        private static FileIndexChangeQueue CreateQueue()
        {
            var registry = new Mock<IDiagnosticRegistry>();

            return new FileIndexChangeQueue(registry.Object);
        }
    }
}
