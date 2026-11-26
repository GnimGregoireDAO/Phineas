import { Link } from 'react-router-dom'
import { formatDateTime, formatMoney } from '../format'
import { transactionMessages as m } from '../messages'
import type { Transaction } from '../types'
import { PaymentBadge, TransactionStatusBadge } from './TransactionBadges'

function TransactionTable({ transactions }: { transactions: Transaction[] }) {
  return (
    <div className="vehicle-table-wrap">
      <table className="vehicle-table">
        <thead>
          <tr>
            <th scope="col">{m.columnDate}</th>
            <th scope="col">{m.columnClient}</th>
            <th scope="col">{m.columnVehicle}</th>
            <th scope="col">{m.columnKind}</th>
            <th scope="col">{m.columnAmount}</th>
            <th scope="col">{m.columnStatus}</th>
            <th scope="col">{m.columnPayment}</th>
            <th scope="col">
              <span className="visually-hidden">{m.open}</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {transactions.map((item) => (
            <tr key={item.id}>
              <td data-label={m.columnDate}>{formatDateTime(item.createdAt)}</td>
              <td data-label={m.columnClient}>
                <strong>{item.clientName}</strong>
              </td>
              <td data-label={m.columnVehicle}>{item.vehicleLabel}</td>
              <td data-label={m.columnKind}>{m.kind[item.kind]}</td>
              <td data-label={m.columnAmount}>{formatMoney(item.totalAmount)}</td>
              <td data-label={m.columnStatus}>
                <TransactionStatusBadge status={item.status} />
              </td>
              <td data-label={m.columnPayment}>
                <PaymentBadge transaction={item} />
              </td>
              <td data-label={m.open}>
                <Link className="vehicle-open" to={`/transactions/${item.id}`}>
                  {m.open}
                </Link>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

export default TransactionTable