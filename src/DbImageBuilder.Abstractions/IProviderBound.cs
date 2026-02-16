using DbImageBuilder.Abstractions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;
public interface IProviderBound
{
    DbImageProvider Provider { get; }
}