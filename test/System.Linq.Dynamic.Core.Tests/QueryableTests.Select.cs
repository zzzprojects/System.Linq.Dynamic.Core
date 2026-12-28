using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Dynamic.Core.Exceptions;
using System.Linq.Dynamic.Core.Tests.Helpers.Models;
using FluentAssertions;
using Linq.PropertyTranslator.Core;
using QueryInterceptor.Core;
using Xunit;
using Newtonsoft.Json.Linq;
#if AspNetCoreIdentity
using Microsoft.AspNetCore.Identity;
#else
using Microsoft.AspNet.Identity.EntityFramework;
#endif

namespace System.Linq.Dynamic.Core.Tests
{
    public partial class QueryableTests
    {
        [DynamicLinqType]
        public class ClassWithItem
        {
            public string? Item { get; set; }

            public int Value { get; set; }
        }

        [DynamicLinqType]
        public class Example
        {
            public int Field;
            public DateTime Time { get; set; }
            public DateTime? TimeNull { get; set; }
            public DayOfWeek? DOWNull { get; set; }
            public DayOfWeek DOW { get; set; }
            public int Sec { get; set; }
            public int? SecNull { get; set; }

            [DynamicLinqType]
            public class NestedDto
            {
                public string Name { get; set; }

                [DynamicLinqType]
                public class NestedDto2
                {
                    public string Name2 { get; set; }
                }
            }
        }

        public class ExampleWithConstructor
        {
            public DateTime Time { get; set; }
            public DayOfWeek? DOWNull { get; set; }
            public DayOfWeek DOW { get; set; }
            public int Sec { get; set; }
            public int? SecNull { get; set; }
            // public long X { get; set; }

            public ExampleWithConstructor(DateTime t, DayOfWeek? dn, DayOfWeek d, int s, int? sn)
            {
                Time = t;
                DOWNull = dn;
                DOW = d;
                Sec = s;
                SecNull = sn;
            }
        }

        public class ExampleWithConstructor2
        {
            public int? Value { get; set; }

            public ExampleWithConstructor2(bool b)
            {
            }

            public ExampleWithConstructor2(int? value)
            {
                Value = value;
            }
        }

        /// <summary>
        /// Cannot work with property which in base class. https://github.com/StefH/System.Linq.Dynamic.Core/issues/23
        /// </summary>
        [Fact]
        public void Select_Dynamic_PropertyInBaseClass()
        {
            var queryable = new[] { new IdentityUser("a"), new IdentityUser("b") }.AsQueryable();

            var expected = queryable.Select(i => i.Id);
            var dynamic = queryable.Select<string>("Id");

            Assert.Equal(expected.ToArray(), dynamic.ToArray());
        }

        [Fact]
        public void Select_Dynamic_As_WithDot()
        {
            // Assign
            var qry = User.GenerateSampleModels(1).AsQueryable();
            var config = new ParsingConfig
            {
                SupportDotInPropertyNames = true
            };

            // Act
            var result = qry.Select(config, "new (Profile.FirstName as P.FirstName)").ToDynamicArray();

            // Assert
            result.Should().HaveCount(1);
        }

        [Fact]
        public void Select_Dynamic1()
        {
            // Assign
            var qry = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var userRoles1 = qry.Select("new (Roles.Select(Id) as RoleIds)");
            var userRoles2 = qry.Select("new (Roles.Select(it.Id) as RoleIds)");

            // Assert
            userRoles1.Count().Should().Be(1);
            userRoles2.Count().Should().Be(1);
        }

        [Fact]
        public void Select_Dynamic2()
        {
            // Assign
            var qry = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var userRoles = qry.Select("new (Roles.Select(it).ToArray() as Rolez)");

            // Assert
            userRoles.Count().Should().Be(1);
        }

        [Fact]
        public void Select_Dynamic3()
        {
            //Arrange
            List<int> range = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            var testList = User.GenerateSampleModels(100);
            var qry = testList.AsQueryable();

            //Act
            IEnumerable rangeResult = range.AsQueryable().Select("it * it");
            var userNames = qry.Select("UserName");
            var userFirstName = qry.Select("new (UserName, Profile.FirstName as MyFirstName)");
            var userRoles = qry.Select("new (UserName, Roles.Select(Id) AS RoleIds)");

            //Assert
            Assert.Equal(range.Select(x => x * x).ToArray(), rangeResult.Cast<int>().ToArray());

#if NET35
            Assert.Equal(testList.Select(x => x.UserName).ToArray(), userNames.AsEnumerable().Cast<string>().ToArray());
            Assert.Equal(
                testList.Select(x => "{ UserName = " + x.UserName + ", MyFirstName = " + x.Profile.FirstName + " }").ToArray(),
                userFirstName.Cast<object>().Select(x => x.ToString()).ToArray());
            Assert.Equal(testList[0].Roles.Select(x => x.Id).ToArray(), Enumerable.ToArray(userRoles.First().GetDynamicProperty<IEnumerable<Guid>>("RoleIds")));
#else
            Assert.Equal(testList.Select(x => x.UserName).ToArray(), userNames.Cast<string>().ToArray());
            Assert.Equal(
                testList.Select(x => "{ UserName = " + x.UserName + ", MyFirstName = " + x.Profile.FirstName + " }").ToArray(),
                userFirstName.AsDynamicEnumerable().Select(x => x.ToString()).Cast<string>().ToArray());
            Assert.Equal(testList[0].Roles.Select(x => x.Id).ToArray(), Enumerable.ToArray(userRoles.First().RoleIds));
#endif
        }

        [Fact]
        public void Select_Dynamic_Add_Integers()
        {
            // Arrange
            var range = new List<int> { 1, 2 };

            // Act
            IEnumerable rangeResult = range.AsQueryable().Select("it + 1");

            // Assert
            Assert.Equal(range.Select(x => x + 1).ToArray(), rangeResult.Cast<int>().ToArray());
        }

        [Fact]
        public void Select_Dynamic_Add_Strings()
        {
            // Arrange
            var range = new List<string> { "a", "b" };

            // Act
            IEnumerable rangeResult = range.AsQueryable().Select("it + \"c\"");

            // Assert
            Assert.Equal(range.Select(x => x + "c").ToArray(), rangeResult.Cast<string>().ToArray());
        }

        [Fact]
        public void Select_Dynamic_Add_DayOfWeekEnum_And_Integer()
        {
            // Arrange
            var range = new DayOfWeek[] { DayOfWeek.Monday };

            // Act
            var rangeResult = range.AsQueryable().Select("it + 1");

            // Assert
            Assert.Equal(range.Select(x => x + 1).ToArray(), rangeResult.Cast<DayOfWeek>().ToArray());
        }

        [Fact]
        public void Select_Dynamic_Add_Integer_And_DayOfWeekEnum()
        {
            // Arrange
            var range = new int[] { 1 };

            // Act
            var rangeResult = range.AsQueryable().Select("it + DayOfWeek.Monday");

            // Assert - C# semantics: int + enum = enum
            Assert.Equal(range.Select(x => x + DayOfWeek.Monday).ToArray(), rangeResult.Cast<DayOfWeek>().ToArray());
        }

        [Fact]
        public void Select_Dynamic_Subtract_DayOfWeekEnum_And_Integer()
        {
            // Arrange
            var range = new DayOfWeek[] { DayOfWeek.Tuesday };

            // Act
            var rangeResult = range.AsQueryable().Select("it - 1");

            // Assert - C# semantics: enum - int = enum
            Assert.Equal(range.Select(x => x - 1).ToArray(), rangeResult.Cast<DayOfWeek>().ToArray());
        }

        [Fact]
        public void Select_Dynamic_Subtract_DayOfWeekEnum_And_DayOfWeekEnum()
        {
            // Arrange
            var range = new DayOfWeek[] { DayOfWeek.Tuesday };

            // Act
            var rangeResult = range.AsQueryable().Select("it - DayOfWeek.Monday");

            // Assert - C# semantics: enum - enum = underlying int type
            Assert.Equal(range.Select(x => x - DayOfWeek.Monday).ToArray(), rangeResult.Cast<int>().ToArray());
        }

        [Fact]
        public void Select_Dynamic_WithIncludes()
        {
            // Arrange
            var qry = new List<Entities.Employee>().AsQueryable();

            // Act
            string includesX =
                ", it.Company as TEntity__Company, it.Company.MainCompany as TEntity__Company_MainCompany, it.Country as TEntity__Country, it.Function as TEntity__Function, it.SubFunction as TEntity__SubFunction";
            string select = $"new (\"__Key__\" as __Key__, it AS TEntity__{includesX})";

            var userNames = qry.Select(select).ToDynamicList();

            // Assert
            Assert.NotNull(userNames);
        }

        [Fact]
        public void Select_Dynamic_WithPropertyVisitorAndQueryInterceptor()
        {
            var testList = new List<Entities.Employee>
            {
                new Entities.Employee {FirstName = "first", LastName = "last"}
            };
            var qry = testList.AsEnumerable().AsQueryable().InterceptWith(new PropertyVisitor());

            var dynamicSelect = qry.Select("new (FirstName, LastName, FullName)").ToDynamicList();
            Assert.NotNull(dynamicSelect);
            Assert.Single(dynamicSelect);

            var firstEmployee = dynamicSelect.FirstOrDefault();
            Assert.NotNull(firstEmployee);

            Assert.Equal("first last", firstEmployee.FullName);
        }

        [Fact]
        public void Select_Dynamic_TResult()
        {
            //Arrange
            List<int> range = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            var testList = User.GenerateSampleModels(100);
            var qry = testList.AsQueryable();

            //Act
            IEnumerable rangeResult = range.AsQueryable().Select<int>("it * it").ToList();
            var userNames = qry.Select<string>("UserName").ToList();
            var userProfiles = qry.Select<UserProfile>("Profile").ToList();

            //Assert
            Assert.Equal(range.Select(x => x * x).ToList(), rangeResult);
            Assert.Equal(testList.Select(x => x.UserName).ToList(), userNames);
            Assert.Equal(testList.Select(x => x.Profile).ToList(), userProfiles);
        }

        [Fact]
        public void Select_Dynamic_IntoType()
        {
            //Arrange
            List<int> range = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            var testList = User.GenerateSampleModels(10);
            var qry = testList.AsQueryable();

            //Act
            IEnumerable rangeResult = range.AsQueryable().Select(typeof(int), "it * it");
            var userNames = qry.Select(typeof(string), "UserName");
            var userProfiles = qry.Select(typeof(UserProfile), "Profile");

            //Assert
            Assert.Equal(range.Select(x => x * x).Cast<object>().ToList(), rangeResult.ToDynamicList());
            Assert.Equal(testList.Select(x => x.UserName).Cast<object>().ToList(), userNames.ToDynamicList());
            Assert.Equal(testList.Select(x => x.Profile).Cast<object>().ToList(), userProfiles.ToDynamicList());
        }

        [Fact]
        public void Select_Dynamic_IntoTypeWithNullableProperties1()
        {
            // Arrange
            var dates = Enumerable.Repeat(0, 7)
                    .Select((d, i) => new DateTime(2000, 1, 1).AddDays(i).AddSeconds(i))
                    .AsQueryable();
            var config = new ParsingConfig { SupportEnumerationsFromSystemNamespace = false };

            // Act
            IQueryable<Example> result = dates
                .Select(d => new Example { Time = d, DOWNull = d.DayOfWeek, DOW = d.DayOfWeek, Sec = d.Second, SecNull = d.Second });
            IQueryable<Example> resultDynamic = dates
                .Select<Example>(config, "new (it as Time, DayOfWeek as DOWNull, DayOfWeek as DOW, Second as Sec, int?(Second) as SecNull)");

            // Assert
            ((object)resultDynamic.First()).Should().BeEquivalentTo((object)result.First());
            ((object)resultDynamic.Last()).Should().BeEquivalentTo((object)result.Last());
        }

        [Fact]
        public void Select_Dynamic_IntoTypeWithNullableProperties2()
        {
            // Arrange
            var dates = Enumerable.Repeat(0, 7)
                    .Select((d, i) => new DateTime(2000, 1, 1).AddDays(i).AddSeconds(i))
                    .AsQueryable();
            var config = new ParsingConfig { SupportEnumerationsFromSystemNamespace = false };

            // Act
            IQueryable<ExampleWithConstructor> result = dates
                .Select(d => new ExampleWithConstructor(d, d.DayOfWeek, d.DayOfWeek, d.Second, d.Second));
            IQueryable<ExampleWithConstructor> resultDynamic = dates
                .Select<ExampleWithConstructor>(config, "new (it as Time, DayOfWeek as DOWNull, DayOfWeek as DOW, Second as Sec, int?(Second) as SecNull)");

            // Assert
            ((object)resultDynamic.First()).Should().BeEquivalentTo((object)result.First());
            ((object)resultDynamic.Last()).Should().BeEquivalentTo((object)result.Last());
        }

        [Fact]
        public void Select_Dynamic_IntoTypeWithNullableParameterInConstructor()
        {
            // Arrange
            var values = Enumerable.Repeat(0, 3).AsQueryable();
            var config = new ParsingConfig { AllowNewToEvaluateAnyType = true };

            // Act
            var result = values.Select(v => new ExampleWithConstructor2(v));
            var resultDynamic = values.Select<ExampleWithConstructor2>(config, "new (it as value)");

            // Assert
            ((object)resultDynamic.First()).Should().BeEquivalentTo((object)result.First());
            ((object)resultDynamic.Last()).Should().BeEquivalentTo((object)result.Last());
        }

        [Fact]
        public void Select_Dynamic_SystemType1()
        {
            // Arrange
            var config = new ParsingConfig
            {
                AllowNewToEvaluateAnyType = true
            };
            config.UseDefaultDynamicLinqCustomTypeProvider([typeof(DirectoryInfo)]);
            var queryable = new[] { "test" }.AsQueryable();

            // Act
            var result = queryable.Select(config, $"new {typeof(DirectoryInfo).FullName}(~ as path)").ToDynamicArray().First();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(result.Name, "test");
        }

        [Fact]
        public void Select_Dynamic_SystemType2()
        {
            // Arrange
            var config = new ParsingConfig { AllowNewToEvaluateAnyType = true };
            var queryable = new[] { "test" }.AsQueryable();

            // Act
            var result = queryable.Select<DirectoryInfo>(config, "new (~ as path)").ToDynamicArray().First();

            // Assert
            Assert.NotNull(result);
            Assert.Equal(result.Name, "test");
        }

        [Fact]
        public void Select_Dynamic_WithField()
        {
            // Arrange
            var config = new ParsingConfig { AllowNewToEvaluateAnyType = true };
            var queryable = new List<int> { 1, 2 }.AsQueryable();

            // Act
            var projectedData = queryable.Select<Example>(config, $"new {typeof(Example).FullName}(~ as Field)");

            // Assert
            ((Example)projectedData.First()).Field.Should().Be(1);
            ((Example)projectedData.Last()).Field.Should().Be(2);
        }

        [Fact]
        public void Select_Dynamic_IntoKnownNestedType()
        {
            // Arrange
            var config = new ParsingConfig { AllowNewToEvaluateAnyType = true };
            var queryable = new List<string> { "name1", "name2" }.AsQueryable();

            // Act
            var projectedData = queryable.Select<Example.NestedDto>(config, $"new {typeof(Example.NestedDto).FullName}(~ as Name)");

            // Assert
            ((Example.NestedDto)projectedData.First()).Name.Should().Be("name1");
            ((Example.NestedDto)projectedData.Last()).Name.Should().Be("name2");
        }

        [Fact]
        public void Select_Dynamic_IntoKnownNestedTypeSecondLevel()
        {
            // Arrange
            var config = new ParsingConfig { AllowNewToEvaluateAnyType = true };
            var queryable = new List<string> { "name1", "name2" }.AsQueryable();

            // Act
            var projectedData = queryable.Select<Example.NestedDto.NestedDto2>(config, $"new {typeof(Example.NestedDto.NestedDto2).FullName}(~ as Name2)");

            // Assert
            ((object)projectedData.First().Name2).Should().Be("name1");
            ((object)projectedData.Last().Name2).Should().Be("name2");
        }

        [Fact]
        public void Select_Dynamic_RenameParameterExpression_Is_False()
        {
            // Arrange
            var config = new ParsingConfig
            {
                RenameParameterExpression = false
            };
            var queryable = new int[0].AsQueryable();

            // Act
            string result = queryable.Select<int>(config, "it * it").ToString();

            // Assert
            result.Should().Be("System.Int32[].Select(Param_0 => (Param_0 * Param_0))");
        }

        [Fact]
        public void Select_Dynamic_RenameParameterExpression_Is_True()
        {
            // Arrange
            var config = new ParsingConfig
            {
                RenameParameterExpression = true
            };
            var queryable = new int[0].AsQueryable();

            // Act
            string result = queryable.Select<int>(config, "it * it").ToString();

            // Assert
            result.Should().Be("System.Int32[].Select(it => (it * it))");
        }

#if NET461 || NET5_0 || NET6_0 || NET7_0 || NET8_0 || NET9_0 || NET10_0
        [Fact(Skip = "Fails sometimes in GitHub CI build")]
#else
        [Fact]
#endif
        public void Select_Dynamic_JObject_With_Array_Should_Use_Correct_Indexer()
        {
            // Arrange
            var j = new JObject
            {
                {"I", new JValue(9)},
                {"A", new JArray(new[] {1,2,3}) },
                {"L", new JValue(5)}
            };
            var queryable = new[] { j }.AsQueryable();

            // Act
            var result = queryable.Select("new (long(I) as I, (new [] { long(A[0]), long(A[1]), long(A[2])}) as A, long(L) as L)").ToDynamicArray().First();

            // Assert
            Assert.Equal(9, result.I);
            Assert.Equal(5, result.L);
            Assert.Equal(1, result.A[0]);
            Assert.Equal(2, result.A[1]);
            Assert.Equal(3, result.A[2]);
        }

        [Fact]
        public void Select_Dynamic_ReservedKeyword()
        {
            // Arrange
            var queryable = new[] { new { Id = 1, Guid = "a" } }.AsQueryable();

            // Act
            var result = queryable.Select("new (Id, @Guid, 42 as Answer)").ToDynamicArray();

            // Assert
            result.Should().NotBeNull();
        }

        [Fact]
        public void Select_Dynamic_Exceptions()
        {
            //Arrange
            var testList = User.GenerateSampleModels(100, allowNullableProfiles: true);
            var qry = testList.AsQueryable();

            //Act
            Assert.Throws<ParseException>(() => qry.Select("Bad"));
            Assert.Throws<ParseException>(() => qry.Select("Id, UserName"));
            Assert.Throws<ParseException>(() => qry.Select("new Id, UserName"));
            Assert.Throws<ParseException>(() => qry.Select("new (Id, UserName"));
            Assert.Throws<ParseException>(() => qry.Select("new (Id, UserName, Bad)"));
            Action act = () => qry.Select<User>("new User(it.Bad as Bad)");
            act.Should().Throw<ParseException>().WithMessage("No property or field 'Bad' exists in type 'User'");

            Assert.Throws<ArgumentNullException>(() => DynamicQueryableExtensions.Select(null, "Id"));
            Assert.Throws<ArgumentNullException>(() => qry.Select(null));
            Assert.Throws<ArgumentException>(() => qry.Select(""));
            Assert.Throws<ArgumentException>(() => qry.Select(" "));
        }

        [Fact]
        public void Select_Dynamic_Nested_With_SubString()
        {
            // Arrange
            var users = new User[]
            {
                new() { Id = Guid.NewGuid(), UserName = "Luke Skywalker"},
                new() { Id = Guid.NewGuid(), UserName = "Darth Vader"},
                new() { Id = Guid.NewGuid(), UserName = "Han Solo"}
            };
            var queryable = users.AsQueryable();

            // Act
            var result = queryable.Select(x => x.UserName.Substring(0, x.UserName.IndexOf(" "))).ToArray();
            var resultDynamic = queryable.Select("UserName.Substring(0, UserName.IndexOf(\" \"))").ToDynamicArray<string>();

            // Assert
            resultDynamic.Should().BeEquivalentTo(result);
        }

        // 845
        [Theory]
        [InlineData("it + \"txt\" & 99", "_a_txt99")]
        [InlineData("it & \"txt\" + 99", "_a_txt99")]
        [InlineData("99 + it & \"txt\"", "99_a_txt")]
        [InlineData("99 & it + \"txt\"", "99_a_txt")]
        public void Select_Dynamic_StringConcatDifferentTypes(string expression, string expectedResult)
        {
            // Arrange
            var config = new ParsingConfig
            {
                ConvertObjectToSupportComparison = true
            };
            var queryable = new[] { "_a_" }.AsQueryable();

            // Act
            queryable.Select(config, expression).ToDynamicArray<string>()[0].Should().Be(expectedResult);
        }

        [Fact]
        public void Select_Dynamic_ClassWithItemProperty()
        {
            // Arrange
            var data = new []
            {
                new ClassWithItem { Item = "Value1", Value = 1 },
                new ClassWithItem { Item = "Value2", Value = 2 }
            };
            var queryable = data.AsQueryable();

            // Act
            var result = queryable.Select(x => new {x.Item, x.Value }).ToArray();
            var resultDynamic = queryable.Select("new (Item, Value)").ToDynamicArray();

            // Assert
            resultDynamic.Should().BeEquivalentTo(result);
        }
    }
}