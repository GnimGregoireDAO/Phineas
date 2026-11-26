import { Link } from 'react-router-dom'
import { clientMessages } from '../messages'
import type { ClientSummary } from '../types'

function ClientTable({ clients }: { clients: ClientSummary[] }) {
    return (
        <div className="vehicle-table-wrap">
            <table className="vehicle-table">
                <thead>
                <tr>
                    <th scope="col">{clientMessages.columnName}</th>
                    <th scope="col">{clientMessages.columnEmail}</th>
                    <th scope="col">
                        <span className="visually-hidden">{clientMessages.open}</span>
                    </th>
                </tr>
                </thead>
                <tbody>
                {clients.map((item) => (
                    <tr key={item.id}>
                        <td data-label={clientMessages.columnName}>
                            <strong>{item.name}</strong>
                        </td>
                        <td data-label={clientMessages.columnEmail}>{item.email}</td>
                        <td data-label={clientMessages.open}>
                            <Link className="vehicle-open" to={`/clients/${item.id}`}>
                                {clientMessages.open}
                            </Link>
                        </td>
                    </tr>
                ))}
                </tbody>
            </table>
        </div>
    )
}

export default ClientTable