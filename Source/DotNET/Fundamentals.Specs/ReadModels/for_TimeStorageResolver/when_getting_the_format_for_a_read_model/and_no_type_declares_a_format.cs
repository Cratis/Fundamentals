// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

using System.Dynamic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using System.Text.Json.Nodes;
using Cratis.Concepts;
using Cratis.Serialization;

namespace Cratis.ReadModels.for_TimeStorageResolver.when_getting_the_format_for_a_read_model;

public class and_no_type_declares_a_format : Specification
{
    ITypes _types;

    public static TheoryData<Type> ReadModels =>
    [
        typeof(PlainTimes),
        typeof(UnusualMembers),
        typeof(HidingMembers),
        typeof(LooselyTyped),
        typeof(FrameworkMembers),
        typeof(Generic<>),
        typeof(Generic<TimeOnly>),
        typeof(NestingItself<>),
        typeof(NestingItself<TimeOnly>),
        typeof(Tree),
        typeof(SelfKeyed),
        typeof(FromFramework),
        typeof(IAnimal),
        typeof(Animal),
        typeof(Owner),
        typeof(Kind),
        typeof(ClockTime),
        typeof(TimeOnly),
        typeof(TimeOnly?),
        typeof(List<PlainTimes>),
        typeof(Dictionary<,>),
        typeof(PlainTimes[,]),
        typeof(object),
        typeof(string),
        typeof(void),
        typeof(ExpandoObject),
        typeof(JsonObject),
        CreateTypeWithMissingMemberType()
    ];

    void Establish()
    {
        var types = new Mock<ITypes>();
        types.SetupGet(_ => _.All).Returns([typeof(Dog), typeof(Pack<>), typeof(Animal), typeof(Generic<>), typeof(TimeOnly)]);
        _types = types.Object;
    }

    [Theory]
    [MemberData(nameof(ReadModels), DisableDiscoveryEnumeration = true)]
    void should_use_date(Type readModel) => TimeStorageResolver.GetFormatForReadModel(readModel, _types).ShouldEqual(TimeStorageFormat.Date);

    static Type CreateTypeWithMissingMemberType()
    {
        var module = AssemblyBuilder
            .DefineDynamicAssembly(new("TypeWithMissingMemberType"), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("Main");
        var missing = module.DefineType("Missing", TypeAttributes.Public);
        var type = module.DefineType("WithMissingMemberType", TypeAttributes.Public);
        type.DefineField("Value", missing, FieldAttributes.Public);
        return type.CreateType();
    }

    enum Kind
    {
        None = 0
    }

    interface IAnimal
    {
        TimeOnly Fed { get; }
    }

    class PlainTimes
    {
        public TimeOnly Opens { get; set; }
        public TimeOnly? Closes { get; set; }
        public ClockTime? Pauses { get; set; }
    }

    class UnusualMembers
    {
        TimeOnly _time;

        public static TimeOnly Shared { get; set; }
        public TimeOnly WriteOnly { set => _time = value; }
        public ref TimeOnly Reference => ref _time;
        public TimeOnly PrivatelyRead { private get; set; }
        public unsafe TimeOnly* Pointer { get; set; }
        public unsafe delegate*<TimeOnly, void> FunctionPointer { get; set; }
        public TimeOnly this[int index] => _time;
        public TimeOnly this[string key] => _time;
    }

    class Hidden
    {
        public object? Value { get; set; }
        public TimeOnly Same { get; set; }
    }

    class HidingMembers : Hidden
    {
        public new TimeOnly Value { get; set; }
        public new TimeOnly Same { get; set; }
    }

    class LooselyTyped
    {
        public object? Anything { get; set; }
        public dynamic? Dynamic { get; set; }
        public JsonNode? Node { get; set; }
        public JsonElement Element { get; set; }
        public ExpandoObject? Expando { get; set; }
        public System.Collections.IEnumerable? Items { get; set; }
    }

    class FrameworkMembers
    {
        public Type? Type { get; set; }
        public Exception? Exception { get; set; }
        public Func<TimeOnly>? Function { get; set; }
        public Tuple<TimeOnly, PlainTimes>? Tuple { get; set; }
        public (TimeOnly Start, TimeOnly End) Range { get; set; }
        public Lazy<TimeOnly>? Lazy { get; set; }
        public Kind Kind { get; set; }
        public Uri? Uri { get; set; }
    }

    class Generic<T>
    {
        public T? Value { get; set; }
        public Generic<T>? Next { get; set; }
        public Dictionary<string, T>? Values { get; set; }
    }

    class NestingItself<T>
    {
        public T? Value { get; set; }
        public NestingItself<List<T>>? InList { get; set; }
        public NestingItself<T[]>? InArray { get; set; }
        public NestingItself<HashSet<T>>? InSet { get; set; }
        public NestingItself<Queue<T>>? InQueue { get; set; }
        public NestingItself<Stack<T>>? InStack { get; set; }
        public NestingItself<(T First, T Second)>? InTuple { get; set; }
        public NestingItself<NestingItself<T>>? InItself { get; set; }
    }

    class Tree : List<Tree>
    {
        public TimeOnly Opens { get; set; }
    }

    class SelfKeyed : Dictionary<SelfKeyed, IEnumerable<SelfKeyed>>;

    class FromFramework() : Tuple<TimeOnly, int>(default, 0);

    [DerivedType("time-storage-animal")]
    class Animal : IAnimal
    {
        public TimeOnly Fed { get; set; }
        public Owner? Owner { get; set; }
    }

    [DerivedType("time-storage-dog")]
    class Dog : Animal
    {
        public TimeOnly Walked { get; set; }
    }

    [DerivedType("time-storage-pack")]
    class Pack<T> : IAnimal
    {
        public TimeOnly Fed { get; set; }
        public T? Leader { get; set; }
    }

    class Owner
    {
        public IEnumerable<IAnimal> Animals { get; set; } = [];
    }

    record ClockTime(TimeOnly Value) : ConceptAs<TimeOnly>(Value);
}
