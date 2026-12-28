using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using Xunit;

using FluentAssertions;
namespace System.Linq.Dynamic.Core.Tests.MikArea
{

    public class Comparer
    {
        public class Customer
        {
            public string City { get; set; }
            public List<Order> Orders { get; set; }
            public string CompanyName { get; set; }
            public string Phone { get; set; }
        }
        public class Order
        {
        }

        class DataClass1
        {
            public bool IsTrue;
            public string Name;
        }

        class DataClass2
        {
            public bool ISTrue;
            public bool IsTrue;
            public string Name;
        }


        [Fact]
        public void Comparer_OrderBy_And_ThenBy()
        {
            var customers = new List<Customer>
            {
                new Customer { CompanyName = "Ååå" },
                new Customer { CompanyName = "Bbb" },
                new Customer { CompanyName = "Ååå" },
                new Customer { CompanyName = "Bbb" },
                new Customer { CompanyName = "Aaa" },
                new Customer { CompanyName = "Aaa" }
            };

            var culture = new CultureInfo("nb-NO");
            var test1 = customers.AsQueryable().OrderBy(x => x.CompanyName, StringComparer.Create(culture, true)).ToList();
            var test2 = customers.AsQueryable().OrderBy(x => x.CompanyName).ToList();
            var test3 = customers.AsQueryable().OrderBy(x => x.City).ThenBy(x => x.CompanyName, StringComparer.Create(culture, true)).ToList();
            var test2_V2 = customers.AsQueryable()
                .OrderBy("CompanyName");
            var test3_V2 = customers.AsQueryable()
                .OrderBy("City").ThenBy("CompanyName", StringComparer.Create(culture, true));
            var test1_V2 = customers.AsQueryable()
                .OrderBy("CompanyName", StringComparer.Create(culture, true));

            for (var i = 0; i < test2.Count; i++)
            {
                test2.ElementAt(i).CompanyName.Should().Be(test2_V2.ElementAt(i).CompanyName);
            }
            for (var i = 0; i < test1.Count; i++)
            {
                test1.ElementAt(i).CompanyName.Should().Be(test1_V2.ElementAt(i).CompanyName);
            }
            for (var i = 0; i < test3.Count; i++)
            {
                test3.ElementAt(i).CompanyName.Should().Be(test3_V2.ElementAt(i).CompanyName);
            }
        }

        [Fact]
        public void Comparer_GroupBy()
        {
            var customers = new List<Customer> { new Customer { City = "ZZZ" }, new Customer { City = "ZzZ" } };
            var check = customers.GroupBy(x => x.City, StringComparer.InvariantCultureIgnoreCase).ToList();
            var check2 = customers.GroupBy(x => x.City, x => new { Name = x.CompanyName, Phone = x.Phone }, StringComparer.InvariantCultureIgnoreCase).ToList();
            var check3 = customers.GroupBy(x => x.City, x => new { Name = x.CompanyName, Phone = x.Phone }).ToList();

            var check_V2 = customers.AsQueryable().GroupBy("City", StringComparer.InvariantCultureIgnoreCase);
            var check2_V2 = customers.AsQueryable().GroupBy("City", "new(CompanyName as Name, Phone)", StringComparer.InvariantCultureIgnoreCase);
            var check3_V2 = customers.AsQueryable().GroupBy("City", "new(CompanyName as Name, Phone)");

            check.Count.Should().Be(check_V2.Count());
            check2.Count.Should().Be(check2_V2.Count());
            check3.Count.Should().Be(check3_V2.Count());
        }

        [Fact]
        public void Comparer_Parameter_1()
        {
            var isTrue = false;
            var abc = new List<DataClass1> { new DataClass1 { IsTrue = true, Name = "1" } };
            var x = new List<ParameterExpression>
            {
                Expression.Parameter(isTrue.GetType(), "isTrue"),
                Expression.Parameter(abc.GetType(), "abc")
            };

            var config = new ParsingConfig();
            var query = "abc.Where(IsTrue == true)";
            config.IsCaseSensitive = true;
            var e = DynamicExpressionParser.ParseLambda(config, x.ToArray(), null, query);
            var del = e.Compile();
            var result = ((IEnumerable)del.DynamicInvoke(isTrue, abc)).GetEnumerator();
            result.MoveNext();
            var t = result.Current;
            t.Should().NotBeNull();
        }
        [Fact]
        public void Comparer_Parameter_2()
        {

            var isTrue = false;
            var abc = new List<DataClass1> { new DataClass1 { IsTrue = true, Name = "1" } };
            var x = new List<ParameterExpression>
            {
                Expression.Parameter(isTrue.GetType(), "isTrue"),
                Expression.Parameter(abc.GetType(), "abc")
            };

            var config = new ParsingConfig();
            var query = "abc.Where(IsTrue == true)";
            var e = DynamicExpressionParser.ParseLambda(config, x.ToArray(), null, query);
            var del = e.Compile();
            var result = ((IEnumerable)del.DynamicInvoke(isTrue, abc)).GetEnumerator();
            result.MoveNext();
            var t = result.Current;
            t.Should().BeNull();
        }

        [Fact]
        public void Comparer_Property_1()
        {
            var abc = new List<DataClass2> { new DataClass2 { IsTrue = true, Name = "1" } };
            var x = new List<ParameterExpression> { Expression.Parameter(abc.GetType(), "abc") };

            var config = new ParsingConfig();
            var query = "abc.Where(IsTrue == true)";
            config.IsCaseSensitive = true;
            var e = DynamicExpressionParser.ParseLambda(config, x.ToArray(), null, query);
            var del = e.Compile();
            var result = ((IEnumerable)del.DynamicInvoke(abc)).GetEnumerator();
            result.MoveNext();
            var t = result.Current;
            t.Should().NotBeNull();
        }

        [Fact]
        public void Comparer_Property_2()
        {
            var abc = new List<DataClass2> { new DataClass2 { IsTrue = true, Name = "1" } };
            var x = new List<ParameterExpression> { Expression.Parameter(abc.GetType(), "abc") };

            var config = new ParsingConfig();
            var query = "abc.Where(IsTrue == true)";

            object t;
            try
            {
                var e = DynamicExpressionParser.ParseLambda(config, x.ToArray(), null, query);
                var del = e.Compile();
                var result = ((IEnumerable)del.DynamicInvoke(abc)).GetEnumerator();
                result.MoveNext();
                t = result.Current;
            }
            catch
            {
                return;
            }

            t.Should().BeNull();
        }
    }
}